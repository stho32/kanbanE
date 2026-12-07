using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Testsprache für R00039 „Vergebenes Passwort bei der Anmeldung ersetzen“ (I0017) über die REST-API.
// Welt: eingerichtete Instanz, Board „Entwicklung“, `mi` ohne Pflicht (angelegt und gewechselt), `jb` mit Pflicht.
internal sealed partial class VergebenesPasswort(
    Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz, string superadmin) : IAsyncDisposable
{
    public const string Jb = "jb";
    public const string Mi = "mi";
    public const string Vergebenes = "Startpasswort-2026";
    public const string EigenesVonJb = "jb-eigenes-passwort-4711";
    public const string EigenesVonMi = "mi-eigenes-passwort-0815";
    private const string Boardslug = "entwicklung";

    private readonly PasswortpflichtApi _api = new(instanz);
    private readonly PersonenApi _personen = new(instanz, superadmin);
    private string _cookieVonMi = "";

    public string Superadmin => superadmin;
    public string CookieVonMi => _cookieVonMi;
    public PasswortpflichtApi Api => _api;
    public Testinstanz Instanz => instanz;

    public static async Task<VergebenesPasswort> GegebenEingerichtetMitMiUndBoardAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1",
            out var port, logStufe: "Debug");
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            TestContext.Out.WriteLine($"Pflicht-Testinstanz PID={instanz.ProzessId} Port={instanz.Port} DB={datenbank.Name}");
            var (admin, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            var welt = new VergebenesPasswort(datenbank, konfiguration, instanz, admin);
            await welt.LegeBoardEntwicklungAnAsync();
            welt._cookieVonMi = await welt.LegeBenutzerAnUndErsetzeDasVergebeneAsync(Mi, EigenesVonMi);
            return welt;
        }
        catch
        {
            if (instanz is not null)
            {
                await instanz.DisposeAsync();
            }
            await konfiguration.DisposeAsync();
            await datenbank.DisposeAsync();
            throw;
        }
    }

    public async Task<string> LegeBenutzerAnUndErsetzeDasVergebeneAsync(string kuerzel, string eigenes)
    {
        PersonenApi.PruefeBenutzerAngelegt(await _personen.LegeBenutzerMitPasswortAnAsync(kuerzel, Vergebenes));
        return await _api.MeldeAnUndErsetzeDasVergebenePasswortAsync(kuerzel, Vergebenes, eigenes);
    }

    public async Task DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync()
    {
        PersonenApi.PruefeBenutzerAngelegt(await _personen.LegeBenutzerMitPasswortAnAsync(Jb, Vergebenes));
    }

    // Stufe 1 (Lesen) auf „Entwicklung“: so lädt das Board nach dem Wechsel wirklich, statt „nicht gefunden“ zu zeigen.
    public Task GegebenJbHatAufEntwicklungDieStufeAsync(byte stufe) => Aufgabenbestand.GewaehreAsync(datenbank.Verbindungszeichenfolge, Boardslug, Jb, stufe);

    public Task<string> JbMeldetSichMitDemVergebenenPasswortAnAsync() => _api.MeldeAnAsync(Jb, Vergebenes);

    public const string NeuGesetztVonMi = "mi-neu-gesetzt-2026";

    // Der echte Weg zur Pflicht an einem bestehenden Benutzer (R00036): neues Passwort, Pflicht, Sitzungen weg.
    public Task<Apiantwort> DerSuperadminSetztNeuAsync(string kuerzel, string neues) =>
        _api.SendeKoerperAsync("PUT", $"/api/benutzer/{kuerzel}/passwort", JsonSerializer.Serialize(new { neues }), superadmin);

    public Task DieTestumgebungSetztDiePflichtAsync(string anmeldename) =>
        Passwortpflichtsetzer.SetzeAsync(datenbank.Verbindungszeichenfolge, anmeldename);

    public async Task DannNenntWerDiePflichtAsync(string? cookie, bool erwartet, string? autorisierung = null)
    {
        var antwort = await _api.WerAsync(cookie, autorisierung);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(PasswortpflichtApi.MussPasswortAendern(antwort), Is.EqualTo(erwartet), antwort.Inhalt);
    }

    public IReadOnlyList<Weg> RegistrierteWege()
    {
        return instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt")
            .Select(zeile => new Weg(zeile.Text("methode")!, zeile.Text("pfad")!, zeile.Text("anonym")!, zeile.Text("zugangsgrenze")!,
                zeile.Text("passwortpflicht")))
            .ToArray();
    }

    public static string AbrufpfadVon(string muster)
    {
        var mitBoard = muster.Replace("{slug}", Boardslug, StringComparison.Ordinal);
        var mitRest = mitBoard.Replace("{**rest}", "gibt-es-nicht", StringComparison.Ordinal);
        // Eine Ganzzahl-Einschränkung braucht eine Zahl: „beispiel“ träfe den Weg nicht, sondern den Fangweg `* /api/{**rest}`.
        var mitZahl = Regex.Replace(mitRest, @"\{[^}:]+:int\}", "1");
        return Regex.Replace(mitZahl, @"\{[^}]+\}", "beispiel");
    }

    public static IReadOnlyList<string> MethodenFuer(Weg weg) => weg.Methode == "*" ? ["GET", "POST", "PUT", "DELETE"] : [weg.Methode];

    public async Task<string> LiesSchutzbestandAsync()
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT(
                (SELECT Id, PasswortHash, MussPasswortAendern, IstSuperadmin FROM dbo.Benutzer ORDER BY Id FOR JSON PATH),
                (SELECT Id, Kuerzel, Name FROM dbo.Person ORDER BY Id FOR JSON PATH),
                (SELECT IdHash, BenutzerId FROM dbo.Sitzung ORDER BY IdHash FOR JSON PATH),
                (SELECT KeyId, Name FROM dbo.ApiKey ORDER BY Id FOR JSON PATH),
                (SELECT Id, Slug, Titel FROM dbo.Board ORDER BY Id FOR JSON PATH),
                (SELECT Nr, Art FROM dbo.BenutzerEreignis ORDER BY Nr FOR JSON PATH),
                (SELECT Nr FROM dbo.BoardEreignis ORDER BY Nr FOR JSON PATH),
                (SELECT s.Schluessel, e.Farbe FROM dbo.Signal s LEFT JOIN dbo.Signaleinrichtung e ON e.SignalId = s.Id ORDER BY s.Schluessel FOR JSON PATH));
            """;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }

    public async Task<int> ZaehleAsync(string sql)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    public Task<int> PflichtVonAsync(string anmeldename) =>
        ZaehleAsync($"SELECT CAST(MussPasswortAendern AS INT) FROM dbo.Benutzer WHERE Anmeldename = N'{anmeldename}'");

    public Task<int> AnzahlKeysVonAsync(string anmeldename) =>
        ZaehleAsync($"SELECT COUNT(*) FROM dbo.ApiKey k JOIN dbo.Benutzer b ON b.Id = k.BenutzerId WHERE b.Anmeldename = N'{anmeldename}'");

    public Task<int> AnzahlErsetztzeilenVonAsync(string anmeldename) =>
        ZaehleAsync($"""
            SELECT COUNT(*)
              FROM dbo.BenutzerEreignis e
              JOIN dbo.Benutzer b ON b.Id = e.BetroffenerBenutzerId
             WHERE b.Anmeldename = N'{anmeldename}'
               AND e.Art = 'benutzer.passwort-ersetzt'
               AND e.BenutzerId = b.Id
            """);

    public static string Textfeld(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).GetString() ?? "";
    }

    private async Task LegeBoardEntwicklungAnAsync()
    {
        var antwort = await _api.SendeKoerperAsync("POST", "/api/boards", """{"titel":"Entwicklung"}""", superadmin);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(Textfeld(antwort, "slug"), Is.EqualTo(Boardslug));
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await instanz.DisposeAsync();
        }
        finally
        {
            await konfiguration.DisposeAsync();
            await datenbank.DisposeAsync();
        }
    }

    public sealed record Weg(string Methode, string Pfad, string Anonym, string Zugangsgrenze, string? Passwortpflicht)
    {
        public string Name => $"{Methode} {Pfad}";
    }
}
