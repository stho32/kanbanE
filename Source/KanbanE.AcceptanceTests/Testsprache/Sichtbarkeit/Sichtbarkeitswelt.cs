using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Der Text, an dem der Sichtbarkeitstest „Personal“ erkennt (R00136, Angriffsmatrix I0090 E1, E9): jedes Textfeld, das „Personal“ gehört, trägt ihn;
// Zahl- und Datumsfelder tragen Werte, die in „Entwicklung“, in der Vorgabe und in der Welt ohne „Personal“ nirgends vorkommen (Sentinel).
internal static class Marker
{
    public const string Text = "zqx7personal";
    public const string Slug = "zqx7personal";
    public const string Datum = "2077-07-07";
    public const string Zieltermin = "2077-07-17";
    public const string Klasse = "vertraulich";
    public const string Entwicklung = "entwicklung";

    // Was der Scan sucht: der Text und die Sentinel, die ein Textmarker nicht tragen kann.
    public static readonly IReadOnlyList<string> Suchwerte = [Text, Datum, Zieltermin, "\"puffer\":77"];
}

internal sealed record Weltaufgabe(string Adresse, Guid Id);

// Zwei Welten aus demselben Bauer (Angriffsmatrix I0090, Teil „Akteure“): Welt 1 mit „Entwicklung“ und „Personal“, Welt 2 mit denselben Inhalten ohne „Personal“.
// mi ist Administratorin von beiden Boards, jb auf „Entwicklung“ nur eingeladen und auf „Personal“ ohne Recht (mit Sitzung und eigenem Key), ae Administrator
// von „Entwicklung“ ohne Recht auf „Personal“, fr ohne Recht auf beide. Welt-Regel E8: „Personal“ schreibt vor „Entwicklung“, damit jede Id aus einer globalen Folge
// in „Entwicklung“ abweicht und die feste Ausnahmeliste greifen muss — der Kommentar und die Spalte samt Aufgabe von „Personal“ stehen vor allem Neuen von „Entwicklung“
// (Kommentar-Id und Spalten-Id sind Zeile 7), der eine Termin von „Personal“ vor dem ersten Termin von „Entwicklung“ (Termin-Id ist Zeile 6). Die übrigen Zeilen von
// „Personal“ entstehen danach.
internal sealed class Sichtbarkeitswelt : IAsyncDisposable
{
    public const string Json = "application/json";
    private const string Passwort = "welt-passwort-4711";
    private readonly AufgabeAnlegen _basis;
    private readonly Dictionary<string, Guid> _aufgaben = [];

    private Sichtbarkeitswelt(AufgabeAnlegen basis, bool mitPersonal)
    {
        _basis = basis;
        MitPersonal = mitPersonal;
    }

    public bool MitPersonal { get; }

    public Testinstanz Instanz => _basis.Instanz;

    public string Verbindung => _basis.Testdatenbank;

    public AufgabeAnlegen Basis => _basis;

    public string Mi { get; private set; } = "";

    public string JbSitzung { get; private set; } = "";

    public string AeSitzung { get; private set; } = "";

    public string FrSitzung { get; private set; } = "";

    public string Superadmin => _basis.Superadmin;

    public string JbBearer { get; private set; } = "";

    public string AeBearer { get; private set; } = "";

    public int Spalte { get; private set; }

    public int PersonalSpalte { get; private set; }

    public IReadOnlyDictionary<string, Guid> Aufgaben => _aufgaben;

    public static string Koerper(object inhalt) => JsonSerializer.Serialize(inhalt);

    // personalTerminZuerst: false legt den Termin von „Personal“ nach denen von „Entwicklung“ an (Positivkontrolle der Ausnahme, Matrix F14).
    // personalSchreibtZuerst: false legt Spalte, Aufgabe und Kommentar von „Personal“ nach allem Neuen von „Entwicklung“ an (Positivkontrolle, Matrix E8).
    // mitGeteiltenAufgaben: der Zusatz der Anforderung R00158 (Angriffsmatrix I0260, nur Welt 1, nur in deren Tests): drei Aufgaben, deren Kreis „Personal“ ist und die auf
    // „Entwicklung“ liegen, und eine Aufgabe im globalen Kreis NUM; ohne ihn ist die Welt unverändert.
    public static async Task<Sichtbarkeitswelt> GegebenAsync(bool mitPersonal, bool personalTerminZuerst = true, bool personalSchreibtZuerst = true,
        IReadOnlyDictionary<string, string>? umgebung = null, bool mitGeteiltenAufgaben = false)
    {
        Assert.That(!mitGeteiltenAufgaben || mitPersonal, Is.True, "geteilte Aufgaben aus „Personal“ gibt es nur in der Welt mit „Personal“");
        var welt = new Sichtbarkeitswelt(await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(umgebung: umgebung), mitPersonal);
        try
        {
            await welt.BaueAsync(personalTerminZuerst, personalSchreibtZuerst);
            if (mitGeteiltenAufgaben)
            {
                await welt.LegeGeteilteAufgabenAnAsync();
            }

            return welt;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public Task<Apiantwort> LiesAsync(string pfad, string? sitzung, string? bearer = null) =>
        Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: sitzung, Autorisierung: bearer, KoerperbytesLesen: true));

    public Task<Apiantwort> SendeAsync(string methode, string pfad, string? koerper, string? sitzung, string? bearer = null)
    {
        string? inhaltstyp = null;
        if (koerper is not null)
        {
            inhaltstyp = Json;
        }

        return Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, koerper, inhaltstyp, sitzung, Autorisierung: bearer, KoerperbytesLesen: true));
    }

    public async Task<JsonElement> ReicheAsync(string methode, string pfad, object? koerper, string? sitzung = null)
    {
        string? text = null;
        if (koerper is not null)
        {
            text = Koerper(koerper);
        }

        var antwort = await SendeAsync(methode, pfad, text, sitzung ?? Mi);
        Assert.That(antwort.Status, Is.InRange(200, 299), $"Aufbau {methode} {pfad}: {antwort.Inhalt}");
        var hatInhalt = antwort.Inhalt.Length > 0;
        if (!hatInhalt)
        {
            return default;
        }

        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    // Die Zuordnung der Guids zu Namen, damit zwei Welten vergleichbar werden: dieselbe Aufgabe hat in jeder Welt eine andere Guid.
    public IReadOnlyDictionary<Guid, string> Guidnamen() => _aufgaben.ToDictionary(eintrag => eintrag.Value, eintrag => eintrag.Key);

    public ValueTask DisposeAsync() => _basis.DisposeAsync();

    private async Task BaueAsync(bool personalTerminZuerst, bool personalSchreibtZuerst)
    {
        Mi = await _basis.MiAsync();
        await _basis.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        JbSitzung = await _basis.JbAsync();
        AeSitzung = await LegeBenutzerAnAsync("ae", 3);
        FrSitzung = await LegeBenutzerAnAsync("fr", null);
        JbBearer = await LegeKeyAnAsync("jb-key", JbSitzung);
        AeBearer = await LegeKeyAnAsync("ae-key", AeSitzung);
        Spalte = await _basis.SpalteAsync(Marker.Entwicklung, "Zu erledigen");
        await ReicheAsync("POST", "/api/anwendungen", new { kuerzel = "kd", name = "Probewerkzeug" }, Superadmin);

        var personalVorab = MitPersonal && personalSchreibtZuerst;
        if (personalVorab)
        {
            await LegePersonalAnAsync();
            await BauePersonalAufgabeAsync();
        }

        await BaueEntwicklungAsync();
        if (MitPersonal)
        {
            if (!personalVorab)
            {
                await LegePersonalAnAsync();
            }

            if (personalTerminZuerst)
            {
                await ReicheAsync("POST", $"/api/boards/{Marker.Slug}/termine", PersonalTermin());
            }
        }

        await ReicheAsync("POST", $"/api/boards/{Marker.Entwicklung}/termine", new { name = "Release", datum = "2026-12-15", farbe = "red", linie = "gestrichelt", staerke = "dick" });
        if (MitPersonal)
        {
            if (!personalTerminZuerst)
            {
                await ReicheAsync("POST", $"/api/boards/{Marker.Slug}/termine", PersonalTermin());
            }

            await BauePersonalInhalteAsync(personalVorab);
        }

        await GibDerGemeinsamenAufgabeDieKlasseAsync();
    }

    private static object PersonalTermin() => new { name = $"{Marker.Text} Termin", datum = Marker.Datum, farbe = "green", linie = "gepunktet", staerke = "duenn" };

    private async Task<string> LegeBenutzerAnAsync(string anmeldename, byte? stufeAufEntwicklung)
    {
        await Benutzeranlage.LegeAnAsync(Verbindung, anmeldename, Passwort);
        if (stufeAufEntwicklung is { } stufe)
        {
            await Aufgabenbestand.GewaehreAsync(Verbindung, Marker.Entwicklung, anmeldename, stufe);
        }

        var antwort = await _basis.Anmeldung.WennSichEinClientAnmeldetAsync(anmeldename, Passwort);
        var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
        Assert.That(cookie, Is.Not.Null, antwort.Inhalt);
        return cookie!;
    }

    private async Task<string> LegeKeyAnAsync(string name, string sitzung)
    {
        var key = await new ApiKeyApi(Instanz).LegeAnAsync(name, sitzung);
        Assert.That(key.Status, Is.EqualTo(201), key.Inhalt);
        return $"Bearer {BenutzerAnlegen.TextfeldAus(key, "schluessel")}";
    }

    // Der Zusatz von R00158 (Angriffsmatrix I0260, Entscheidung 3): zqx7personal#2 liegt auf „Personal“ und auf „Entwicklung“ (zweiter Platz über dbo.PlatzOben), zqx7personal#3 wurde
    // von „Personal“ nach „Entwicklung“ verschoben (liegt nur dort), aus #2 ist eine Teilaufgabe nach „Entwicklung“ ausgegliedert (entwicklung#4, Quelle #2), und der Superadmin
    // hat auf „Entwicklung“ die Aufgabe NUM#1 im globalen Kreis NUM angelegt (danach gilt wieder der eigene Kreis). Titel und übrige Felder tragen keinen Marker.
    private async Task LegeGeteilteAufgabenAnAsync()
    {
        var urlaub = await LegeAufgabeAnAsync(Marker.Slug, "Urlaubsplan abstimmen");
        await Zweitplatz.PlatziereObenAuchAsync(Verbindung, urlaub, Marker.Entwicklung, "Zu erledigen");
        _aufgaben[$"{Marker.Slug}#2"] = urlaub;

        var raum = await LegeAufgabeAnAsync(Marker.Slug, "Raumplan prüfen");
        await Zweitplatz.VerschiebeAsync(Verbindung, raum, Marker.Slug, Marker.Entwicklung, "Zu erledigen");
        _aufgaben[$"{Marker.Slug}#3"] = raum;

        var teilaufgabe = Guid.NewGuid();
        await ReicheAsync("POST", $"/api/aufgaben/{urlaub}/teilaufgaben", new { id = teilaufgabe, text = "Vertretung klären" });
        var ausgegliedert = await ReicheAsync("POST", $"/api/aufgaben/{urlaub}/teilaufgaben/{teilaufgabe}/ausgliedern", new { board = Marker.Entwicklung, version = 1 });
        _aufgaben[$"{Marker.Entwicklung}#4"] = ausgegliedert.GetProperty("id").GetGuid();

        await ReicheAsync("POST", "/api/nummernkreise", new { praefix = "NUM" }, Superadmin);
        await ReicheAsync("PUT", $"/api/boards/{Marker.Entwicklung}/nummernkreis", new { kreis = "NUM" }, Superadmin);
        _aufgaben["NUM#1"] = await LegeAufgabeAnAsync(Marker.Entwicklung, "Globale Aufgabe");
        await ReicheAsync("PUT", $"/api/boards/{Marker.Entwicklung}/nummernkreis", new { kreis = "eigen" }, Superadmin);
    }

    private async Task BaueEntwicklungAsync()
    {
        var login = await LegeAufgabeAnAsync(Marker.Entwicklung, "Login reparieren");
        await ReicheAsync("POST", $"/api/aufgaben/{login}/kommentare", new { text = "Läuft jetzt" });
        await ReicheAsync("POST", $"/api/aufgaben/{login}/teilaufgaben", new { id = Guid.NewGuid(), text = "Passwort prüfen" });
        await ReicheAsync("PUT", $"/api/aufgaben/{login}/zustaendige/mi", null);
        await ReicheAsync("PUT", $"/api/aufgaben/{login}/herkunft/kd:login", null);
        _aufgaben[$"{Marker.Entwicklung}#1"] = login;
        _aufgaben[$"{Marker.Entwicklung}#2"] = await LegeAufgabeAnAsync(Marker.Entwicklung, "Berichte prüfen");
        var gemeinsam = await LegeAufgabeAnAsync(Marker.Entwicklung, "Gemeinsame Aufgabe");
        await ReicheAsync("PATCH", $"/api/aufgaben/{gemeinsam}", new { beschreibung = "## Beide Boards sehen das", labels = new[] { "gemeinsam" } });
        await ReicheAsync("POST", $"/api/aufgaben/{gemeinsam}/kommentare", new { text = "Ein Kommentar der Aufgabe" });
        await ReicheAsync("POST", $"/api/aufgaben/{gemeinsam}/teilaufgaben", new { id = Guid.NewGuid(), text = "Eine Teilaufgabe der Aufgabe" });
        _aufgaben[$"{Marker.Entwicklung}#3"] = gemeinsam;
        await ReicheAsync("POST", $"/api/boards/{Marker.Entwicklung}/spalten", new { name = "Zu prüfen" });
    }

    private async Task LegePersonalAnAsync()
    {
        var angelegt = await ReicheAsync("POST", "/api/boards", new { titel = Marker.Text });
        Assert.That(angelegt.GetProperty("slug").GetString(), Is.EqualTo(Marker.Slug), "der Titel ergibt den Slug des Markers");
    }

    // Die Spalte und die Aufgabe von „Personal“ mit Kommentar (Welt-Regel E8: die Kommentar-Id und die Spalten-Id sind Zeile 7 der festen Liste). Alles, was
    // „Personal“ gehört, trägt den Marker; die Aufgabe nur auf „Personal“ trägt ihn in jedem ihrer Felder (Welt-Regel E1).
    private async Task BauePersonalAufgabeAsync()
    {
        var board = $"/api/boards/{Marker.Slug}";
        await ReicheAsync("POST", $"{board}/spalten", new { name = $"{Marker.Text} Spalte" });
        PersonalSpalte = await Datenbankleser.LiesIntAsync(Verbindung, $"SELECT TOP 1 s.Id FROM dbo.Spalte s JOIN dbo.Board b ON b.Id = s.BoardId WHERE b.Slug = N'{Marker.Slug}' ORDER BY s.Id;");
        await ReicheAsync("PATCH", $"{board}/spalten/{PersonalSpalte}/einstellungen", new { notiz = Marker.Text, farbe = "violet", eigentuemer = "human" });
        var angelegt = await ReicheAsync("POST", "/api/aufgaben", new { titel = $"{Marker.Text} Aufgabe", board = Marker.Slug, key = Marker.Text });
        var aufgabe = angelegt.GetProperty("id").GetGuid();
        await ReicheAsync("PATCH", $"/api/aufgaben/{aufgabe}", new { beschreibung = $"## {Marker.Text} Beschreibung", labels = new[] { Marker.Text } });
        await ReicheAsync("POST", $"/api/aufgaben/{aufgabe}/kommentare", new { text = $"{Marker.Text} Kommentar" });
        await ReicheAsync("POST", $"/api/aufgaben/{aufgabe}/teilaufgaben", new { id = Guid.NewGuid(), text = $"{Marker.Text} Teilaufgabe" });
        await ReicheAsync("PUT", $"/api/aufgaben/{aufgabe}/herkunft/kd:{Marker.Text}", null);
        var reservierung = await Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, $"/api/aufgaben/{aufgabe}/reservierung",
            Cookie: Mi, Zusatzkoepfe: [new("X-KanbanE-Instanz", Marker.Text)]));
        Assert.That(reservierung.Status, Is.EqualTo(200), reservierung.Inhalt);
        _aufgaben[$"{Marker.Slug}#1"] = aufgabe;
    }

    private async Task BauePersonalInhalteAsync(bool aufgabeSchonDa)
    {
        var board = $"/api/boards/{Marker.Slug}";
        if (!aufgabeSchonDa)
        {
            await BauePersonalAufgabeAsync();
        }

        await ReicheAsync("PUT", $"{board}/info", new { text = $"{Marker.Text} Info" });
        await ReicheAsync("PUT", $"{board}/klassenquelle", new { quelle = "eigene" });
        await ReicheAsync("POST", $"{board}/klassen", new { schluessel = Marker.Klasse, bezeichnung = $"{Marker.Text} vertraulich", farbe = "red" });
        await ReicheAsync("PUT", $"{board}/transkripte", new { erfassen = false });
        await ReicheAsync("PUT", $"{board}/rechnen-ab", new { datum = Marker.Datum });
        await ReicheAsync("PATCH", $"{board}/fever",
            new { puffer = 77, perzentil = 70, wochentage = 7, gelb = new { von = 11, bis = 55 }, rot = new { von = 33, bis = 88 }, aufloesung = "woche", zieltermin = Marker.Zieltermin });
        // I0109 (R00166, Angriffsmatrix I0109): Kanten zu einer Aufgabe, die nur „Personal“ sieht — `entwicklung#1` braucht `zqx7personal#1`, `zqx7personal#1` braucht `entwicklung#2`, beide Aufgaben
        // sind verwandt mit `zqx7personal#1`. Wer „Personal“ nicht sieht, darf an `entwicklung#1` und `#2` nichts davon erkennen: weder den Titel mit dem Marker, noch eine Kante, noch ein Warten.
        var personalAufgabe = _aufgaben[$"{Marker.Slug}#1"];
        await ReicheAsync("PUT", $"/api/aufgaben/{_aufgaben[$"{Marker.Entwicklung}#1"]}/braucht/{personalAufgabe}", null);
        await ReicheAsync("PUT", $"/api/aufgaben/{personalAufgabe}/braucht/{_aufgaben[$"{Marker.Entwicklung}#2"]}", null);
        await ReicheAsync("PUT", $"/api/aufgaben/{_aufgaben[$"{Marker.Entwicklung}#2"]}/verwandt/{personalAufgabe}", null);
        var gemeinsam = _aufgaben[$"{Marker.Entwicklung}#3"];
        var erste = await Datenbankleser.TextAsync(Verbindung, $"SELECT TOP 1 s.Name FROM dbo.Spalte s JOIN dbo.Board b ON b.Id = s.BoardId WHERE b.Slug = N'{Marker.Slug}' ORDER BY s.Id;");
        await Zweitplatz.PlatziereAuchAsync(Verbindung, gemeinsam, Marker.Slug, erste);
    }

    // „entwicklung#3“ trägt den Schlüssel `vertraulich`; nur „Personal“ führt die Klasse. In der Welt ohne „Personal“ ist es ein Schlüssel, den kein Board führt.
    private async Task GibDerGemeinsamenAufgabeDieKlasseAsync()
    {
        var gemeinsam = _aufgaben[$"{Marker.Entwicklung}#3"];
        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.Klasse WHERE Schluessel = @Schluessel) INSERT INTO dbo.Klasse (Schluessel) VALUES (@Schluessel);
            UPDATE dbo.Aufgabe SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = @Schluessel) WHERE Id = @Aufgabe;
            """;
        befehl.Parameters.AddWithValue("@Schluessel", Marker.Klasse);
        befehl.Parameters.AddWithValue("@Aufgabe", gemeinsam);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.GreaterThanOrEqualTo(1), "die gemeinsame Aufgabe trägt den Klassenschlüssel");
    }

    private async Task<Guid> LegeAufgabeAnAsync(string board, string titel)
    {
        var angelegt = await ReicheAsync("POST", "/api/aufgaben", new { titel, board });
        return angelegt.GetProperty("id").GetGuid();
    }
}
