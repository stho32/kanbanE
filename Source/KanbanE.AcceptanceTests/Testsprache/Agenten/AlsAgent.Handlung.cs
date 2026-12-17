using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;
using static KanbanE.AcceptanceTests.Testsprache.Keys.KeyAufrufe;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00111 K6–K9 (I0032, F0064): jeder Schreibweg der festen Key-Liste trägt die handelnde Person in jede Zeile mit Personenspalte und den Benutzer des Keys
// in jede Benutzerspalte. Gelesen wird in der Datenbank, nicht über die Antwort; eine neue Spalte oder ein neuer Weg macht die Abtastung rot.
internal sealed partial class AlsAgent
{
    private const string FortschrittWeg = "PUT /api/aufgaben/{guid}/fortschritt";
    private const string FortschrittEntfernenWeg = "DELETE /api/aufgaben/{guid}/fortschritt";
    private const string BrauchtWeg = "PUT /api/aufgaben/{guid}/braucht/{vorgaenger}";
    private const string BrauchtEntfernenWeg = "DELETE /api/aufgaben/{guid}/braucht/{vorgaenger}";
    private const string VerwandtWeg = "PUT /api/aufgaben/{guid}/verwandt/{andere}";
    private const string VerwandtEntfernenWeg = "DELETE /api/aufgaben/{guid}/verwandt/{andere}";
    private const string CommitsWeg = "POST /api/aufgaben/{guid}/commits";
    private const string SammelWeg = "PATCH /api/aufgaben";
    private const string ListeWeg = "POST /api/aufgaben/mehrere";
    private const string ReservierenWeg = "POST /api/aufgaben/{guid}/reservierung";
    private const string FreigebenWeg = "DELETE /api/aufgaben/{guid}/reservierung";
    private const string ZiehenWeg = "POST /api/boards/{slug}/ziehen";
    private const string OhneBoardWeg = "POST /api/aufgaben/ohne-board";

    // Tabelle, Schlüsselspalte, Personenspalte (null: nur ein Benutzer), Benutzerspalte.
    public static readonly ImmutableArray<Handlungsspalte> Handlungsspalten =
    [
        new("dbo.BoardEreignis", "Nr", "PersonId", "BenutzerId"),
        new("dbo.AufgabeEreignis", "Nr", "PersonId", "BenutzerId"),
        new("dbo.Spaltenwechsel", "Nr", "PersonId", "BenutzerId"),
        new("dbo.AufgabeKommentar", "Id", "PersonId", "BenutzerId"),
        new("dbo.AufgabeTeilaufgabe", "Id", "AngelegtVonPersonId", "AngelegtVonBenutzerId"),
        new("dbo.AufgabeTeilaufgabe", "Id", "GeaendertVonPersonId", "GeaendertVonBenutzerId"),
        new("dbo.BoardInfo", "BoardId", "GeaendertVonPersonId", "GeaendertVonBenutzerId"),
        new("dbo.AufgabeFortschritt", "AufgabeId", "GesetztVonPersonId", "GesetztVonBenutzerId"),
        new("dbo.AufgabeReservierung", "AufgabeId", "PersonId", "BenutzerId"),
        new("dbo.Aufgabe", "Id", null, "AngelegtVonBenutzerId"),
        new("dbo.Aufgabe", "Id", null, "GeaendertVonBenutzerId"),
        new("dbo.AufgabeAusgliederung", "AufgabeId", null, "BenutzerId"),
        new("dbo.Board", "Id", null, "AngelegtVonBenutzerId"),
        new("dbo.Board", "Id", null, "GeaendertVonBenutzerId"),
        new("dbo.Spalte", "Id", null, "AngelegtVonBenutzerId"),
        new("dbo.Spalte", "Id", null, "GeaendertVonBenutzerId")
    ];

    // Schreibwege, die keine Zeile mit Personenspalte schreiben: POST /api/personen legt eine Person an (AngelegtVonBenutzerId, kein Handelnder),
    // DELETE …/fortschritt löscht die Zeile und hinterlässt keine.
    public static readonly ImmutableArray<string> WegeOhnePersonenzeile = ["POST /api/personen", "DELETE /api/aufgaben/{guid}/fortschritt"];

    public static IReadOnlyList<string> AlleSchreibwege =>
        [.. NeunzehnSchreibwege, FortschrittWeg, FortschrittEntfernenWeg, BrauchtWeg, BrauchtEntfernenWeg, VerwandtWeg, VerwandtEntfernenWeg, CommitsWeg, SammelWeg, ListeWeg, ReservierenWeg, FreigebenWeg, ZiehenWeg, OhneBoardWeg];

    // Spielt die Schreibwege in einer Reihenfolge, in der jeder sein Ziel findet; nach jedem Weg ruft nachSchritt auf.
    public async Task<IReadOnlyList<(string Weg, int Status, string Code)>> SpieleAlleSchreibwegeAsync(Ziel ziel, string? bearer, string? cookie,
        string kuerzel, string[] kopf, Func<string, Apiantwort, Task>? nachSchritt = null)
    {
        var folge = new List<(string, int, string)>();
        var wer = Mit(kopf);

        async Task<Apiantwort> Schritt(string weg, string methode, string pfad, string? inhalt)
        {
            var koepfe = wer;
            var brauchtInstanz = weg is ReservierenWeg or FreigebenWeg or ZiehenWeg;
            if (brauchtInstanz)
            {
                koepfe = [.. wer, new(Instanzkopf, "handlungsprobe")];
            }

            var antwort = await _keys.RufeAsync(methode, pfad, bearer, cookie, inhalt, zusatzkoepfe: koepfe);
            folge.Add((weg, antwort.Status, FehlercodeOderLeer(antwort)));
            if (nachSchritt is not null)
            {
                await nachSchritt(weg, antwort);
            }

            return antwort;
        }

        var w = NeunzehnSchreibwege;
        await Schritt(w[0], "POST", "/api/boards", Koerper(new { titel = "Agentenboard " + kuerzel }));
        var angelegt = await Schritt(w[3], "POST", "/api/aufgaben", Koerper(new { titel = "Release prüfen " + kuerzel, board = ziel.Slug, spalte = ziel.Spalte }));
        var aufgabe = ziel.Aufgabe;
        if (angelegt.Status == 201)
        {
            aufgabe = JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("id").GetGuid();
        }

        // I0098: die Aufgabe ohne Board schreibt dieselbe handelnde Person in ihr Ereignis wie das Anlegen mit Board.
        await Schritt(OhneBoardWeg, "POST", "/api/aufgaben/ohne-board", Koerper(new { titel = "Gedanke " + kuerzel }));
        var a = $"/api/aufgaben/{aufgabe}";
        await Schritt(w[4], "PATCH", a, Koerper(new { beschreibung = "## Probe" }));
        // I0036: die Sammeländerung trägt dieselbe handelnde Person in jede Zeile wie der Einzelweg.
        await Schritt(SammelWeg, "PATCH", "/api/aufgaben", AufgabeLesen.Sammelkoerper((aufgabe, $"\"titel\":\"Sammel {kuerzel}\"")));
        // I0096: die Liste trägt dieselbe handelnde Person in jede Zeile (Aufgabe, Verlauf, Zugang) wie der Einzelweg.
        await Schritt(ListeWeg, "POST", "/api/aufgaben/mehrere", Koerper(new { board = ziel.Slug, spalte = ziel.Spalte, aufgaben = new[] { "Liste A " + kuerzel, "Liste B " + kuerzel } }));
        await Schritt(w[11], "POST", a + "/kommentare", Koerper(new { text = "Läuft" }));
        var teil = await Schritt(w[12], "POST", a + "/teilaufgaben", Koerper(new { text = "Probe" }));
        var zweite = await Schritt(w[12], "POST", a + "/teilaufgaben", Koerper(new { text = "Zweite" }));
        var teilId = TeilId(teil);
        var zweiteId = TeilId(zweite);
        await Schritt(w[14], "DELETE", $"{a}/teilaufgaben/{zweiteId}?version=1", null);
        await Schritt(w[13], "PATCH", $"{a}/teilaufgaben/{teilId}", Koerper(new { text = "Geänderte Probe" }));
        await Schritt(w[15], "POST", a + "/teilaufgaben/entfernen", $"{{\"teilaufgaben\":[{{\"id\":\"{teilId}\",\"version\":2}}]}}");
        await Schritt(w[16], "POST", a + "/teilaufgaben/wiederherstellen", $"{{\"teilaufgaben\":[\"{teilId}\"]}}");
        await Schritt(w[17], "POST", $"{a}/teilaufgaben/{teilId}/ausgliedern", Koerper(new { board = ziel.Slug, version = 3 }));
        await Schritt(w[1], "POST", $"/api/boards/{ziel.Slug}/bewegen", Koerper(new { aufgabe, spalte = ziel.Weiter }));
        await Schritt(w[2], "PUT", $"/api/boards/{ziel.Slug}/info", Koerper(new { text = "Factory läuft " + kuerzel }));
        await Schritt(w[5], "PUT", a + "/herkunft/kd:probe", null);
        await Schritt(w[6], "DELETE", a + "/herkunft/kd:probe", null);
        await Schritt(CommitsWeg, "POST", a + "/commits", Koerper(new { commits = new[] { "kd:3f2a9c1" } }));
        await Schritt(w[7], "PUT", a + "/signale/probe", null);
        await Schritt(w[8], "DELETE", a + "/signale/probe", null);
        await Schritt(w[9], "PUT", a + "/zustaendige/mi", null);
        await Schritt(w[10], "DELETE", a + "/zustaendige/mi", null);
        await Schritt(FortschrittWeg, "PUT", a + "/fortschritt", Koerper(new { prozent = 50, kurzstatus = "Tests laufen" }));
        await Schritt(FortschrittEntfernenWeg, "DELETE", a + "/fortschritt", null);
        // I0109: die vier Wege der Abhängigkeiten schreiben je Änderung eine Historienzeile mit der handelnden Person; das Gegenstück ist die Aufgabe des Ziels.
        await Schritt(BrauchtWeg, "PUT", $"{a}/braucht/{ziel.Aufgabe}", null);
        await Schritt(BrauchtEntfernenWeg, "DELETE", $"{a}/braucht/{ziel.Aufgabe}", null);
        await Schritt(VerwandtWeg, "PUT", $"{a}/verwandt/{ziel.Aufgabe}", null);
        await Schritt(VerwandtEntfernenWeg, "DELETE", $"{a}/verwandt/{ziel.Aufgabe}", null);
        await Schritt(ReservierenWeg, "POST", ReservierungsPfad(aufgabe), null);
        await Schritt(FreigebenWeg, "DELETE", ReservierungsPfad(aufgabe), null);
        await Schritt(ZiehenWeg, "POST", $"/api/boards/{ziel.Slug}/ziehen", Koerper(new { von = ErsteSpalte }));
        await Schritt(w[18], "POST", "/api/personen", Koerper(new { kuerzel, name = "Agent " + kuerzel, art = "agent" }));
        Assert.That(folge.Select(schritt => schritt.Item1).Distinct(), Is.EquivalentTo(AlleSchreibwege), "jeder Weg der Liste wurde gespielt");
        return folge;
    }

    public async Task<IReadOnlyList<string>> SchreibwegeDerInstanzAsync()
    {
        var antwort = await _keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte"));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Where(weg => weg.GetProperty("zugangsgrenze").GetString() == "auch-key" && weg.GetProperty("methode").GetString() is "POST" or "PUT" or "PATCH" or "DELETE")
            // R00147 (I0046): die Einstellungswege (Wirkung board, Stufe administrator) bedient der Key nur als eigene Person; ein Agent bekommt dort 403 und schreibt nie als entw.
            .Where(weg => !(weg.TryGetProperty("wirkung", out var wirkung) && wirkung.GetString() == "board" && weg.TryGetProperty("mindeststufe", out var stufe) && stufe.GetString() == "administrator"))
            .Select(weg => $"{weg.GetProperty("methode").GetString()} {weg.GetProperty("pfad").GetString()}")
            .ToList();
    }

    public async Task<Dictionary<string, (string? Person, string Benutzer)>> LiesHandlungszeilenAsync()
    {
        var zeilen = new Dictionary<string, (string?, string)>();
        await using var verbindung = new SqlConnection(_keys.Testdatenbank);
        await verbindung.OpenAsync();
        foreach (var spalte in Handlungsspalten)
        {
            var personenspalte = spalte.Person ?? "NULL";
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = $"SELECT CAST({spalte.Schluessel} AS NVARCHAR(60)), CAST({personenspalte} AS NVARCHAR(20)), CAST({spalte.Benutzer} AS NVARCHAR(20)) FROM {spalte.Tabelle}";
            await using var leser = await befehl.ExecuteReaderAsync();
            while (await leser.ReadAsync())
            {
                string? person = null;
                if (!leser.IsDBNull(1))
                {
                    person = leser.GetString(1);
                }

                zeilen[$"{spalte.Tabelle}.{spalte.Person ?? spalte.Benutzer}|{leser.GetString(0)}"] = (person, leser.GetString(2));
            }
        }

        return zeilen;
    }

    public async Task<IReadOnlyList<string>> SpaltenOhneEinordnungAsync(IReadOnlyDictionary<string, string> keineHandlung)
    {
        await using var verbindung = new SqlConnection(_keys.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT('dbo.', t.name, '.', c.name)
              FROM sys.columns c
              JOIN sys.tables  t ON t.object_id = c.object_id
             WHERE (c.name LIKE '%PersonId' OR c.name LIKE '%BenutzerId')
               AND t.name <> 'Schemamigration'
             ORDER BY t.name, c.name;
            """;
        var gefunden = new List<string>();
        await using (var leser = await befehl.ExecuteReaderAsync())
        {
            while (await leser.ReadAsync())
            {
                gefunden.Add(leser.GetString(0));
            }
        }

        var eingeordnet = Handlungsspalten.SelectMany(spalte => new[] { $"{spalte.Tabelle}.{spalte.Person}", $"{spalte.Tabelle}.{spalte.Benutzer}" }).ToHashSet();
        return gefunden.Where(name => !eingeordnet.Contains(name) && !keineHandlung.ContainsKey(name)).ToList();
    }

    private static string TeilId(Apiantwort antwort)
    {
        var hatId = antwort.Status == 201;
        if (!hatId)
        {
            return Guid.Empty.ToString();
        }

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("id").ToString();
    }

    internal sealed record Handlungsspalte(string Tabelle, string Schluessel, string? Person, string Benutzer);
}
