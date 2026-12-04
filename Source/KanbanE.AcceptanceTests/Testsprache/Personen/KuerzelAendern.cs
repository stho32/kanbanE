using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

// Testsprache „Kürzel ändern“ (R00052, I0199/I0200): Ausgangszustand nur über die Wege der Anwendung.
internal sealed class KuerzelAendern : IAsyncDisposable
{
    public const string Board = "entwicklung";
    private const string Json = "application/json";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;
    private readonly PersonenApi _personen;
    private readonly AufgabeApi _aufgaben;
    private readonly Dictionary<string, Guid> _aufgabenJeTitel = [];

    private KuerzelAendern(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz, string superadmin, string mi, string jb)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
        Superadmin = superadmin;
        Mi = mi;
        Jb = jb;
        _personen = new PersonenApi(instanz, superadmin);
        _aufgaben = new AufgabeApi(instanz);
    }

    public string Superadmin { get; }

    public string Mi { get; }

    public string Jb { get; }

    public static async Task<KuerzelAendern> GegebenEingerichtetMitMiJbUndBoardAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            TestContext.Out.WriteLine($"Kürzel-Testinstanz PID={instanz.ProzessId} Port={instanz.Port} DB={datenbank.Name}");
            var (superadmin, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            var personen = new PersonenApi(instanz, superadmin);
            var mi = await personen.RichteBenutzerEinAsync("mi");
            var jb = await personen.RichteBenutzerEinAsync("jb");
            var welt = new KuerzelAendern(datenbank, konfiguration, instanz, superadmin, mi, jb);
            await welt.LegeBoardMitRechtFuerMiAnAsync();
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

    // Rechenbeispiel aus R00052 K2: pk zuständig an zwei Aufgaben, Erwähnungen in 2 Aufgaben und 1 Info-Bereich, @pkx zählt nicht.
    public async Task GegebenDerAgentPkMitZustaendigkeitenUndErwaehnungenAsync()
    {
        await GegebenEinAgentAsync(Superadmin, "pk", "Prüfagent");
        await GegebenEinAgentAsync(Mi, "entw", "Entwickler");
        await GegebenEineAufgabeAsync("Login reparieren", ["pk"]);
        var suche = await GegebenEineAufgabeAsync("Suche verbessern", ["pk"]);
        await GegebenEineBeschreibungAsync(suche, "Frage an @PK, danach @pk.");
        await GegebenEineAufgabeAsync("Review @pk", null);
        await GegebenEineAufgabeAsync("Rückfrage @pkx", null);
        var info = await _instanz.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/boards/{Board}/info",
            JsonSerializer.Serialize(new { text = "Urlaub: @pk bis Freitag" }), Json, Superadmin));
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
    }

    public async Task GegebenEinAgentAsync(string cookie, string kuerzel, string name)
    {
        var antwort = await _personen.SendeAsync(JsonSerializer.Serialize(new { kuerzel, name, art = "agent" }), cookie);
        PersonenApi.PruefeAngelegt(antwort, kuerzel, name, "agent");
    }

    public async Task<Guid> GegebenEineAufgabeAsync(string titel, string[]? zustaendige)
    {
        var antwort = await _aufgaben.LegeAnAsync(Mi, titel, Board, zustaendige);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        var id = Guid.Parse(Textfeld(antwort, "id"));
        _aufgabenJeTitel[titel] = id;
        return id;
    }

    public Task<Apiantwort> MiLegtAufgabeMitZustaendigemAnAsync(string titel, string zustaendiger) =>
        _aufgaben.LegeAnAsync(Mi, titel, Board, [zustaendiger]);

    public Task<Apiantwort> FolgenAsync(string kuerzel, string neu, string? cookie, string? autorisierung = null) =>
        _instanz.SendeAsync(KuerzelApi.Folgen(kuerzel, neu, cookie, autorisierung));

    public Task<Apiantwort> WechselAsync(string kuerzel, string koerper, string? cookie, string? autorisierung = null) =>
        _instanz.SendeAsync(KuerzelApi.Wechsel(kuerzel, koerper, cookie, autorisierung));

    public async Task<string> StandDerFolgenAsync(string kuerzel, string neu)
    {
        var antwort = await FolgenAsync(kuerzel, neu, Superadmin);
        Assert.That(antwort.Status, Is.EqualTo(200));
        var koepfe = Standkoepfe(antwort);
        Assert.That(koepfe, Has.Length.EqualTo(1));
        var stand = koepfe.Single()["ETag:".Length..].TrimStart();
        Assert.That(stand, Does.Match("^\"person-[1-9][0-9]*\"$"));
        return stand;
    }

    public static string[] Standkoepfe(Apiantwort antwort) =>
        antwort.Kopfzeilen.Where(kopf => kopf.StartsWith("ETag:", StringComparison.OrdinalIgnoreCase)).ToArray();

    public Task<Apiantwort> BestaetigeMitStandAsync(string kuerzel, string neu, string cookie, string stand)
    {
        var anfrage = KuerzelApi.Wechsel(kuerzel, KuerzelApi.Bestaetigt(neu), cookie);
        return _instanz.SendeAsync(anfrage with { Zusatzkoepfe = [new("If-Match", stand)] });
    }

    public async Task WennDerSuperadminAendertUndBestaetigtAsync(string alt, string neu, string name)
    {
        var antwort = await WechselAsync(alt, KuerzelApi.Bestaetigt(neu), Superadmin);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var felder = KuerzelApi.Felder(antwort);
        Assert.That(felder.Keys, Is.EquivalentTo(new[] { "kuerzel", "name" }));
        Assert.That(felder["kuerzel"].GetString(), Is.EqualTo(neu));
        Assert.That(felder["name"].GetString(), Is.EqualTo(name));
    }

    public async Task<IReadOnlyList<string>> ZustaendigeDerKarteAsync(string titel)
    {
        var antwort = await _aufgaben.LiesAsync(Mi, _aufgabenJeTitel[titel].ToString("D"));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("zustaendige").EnumerateArray()
            .Select(zustaendiger => zustaendiger.GetProperty("kuerzel").GetString() ?? "").ToList();
    }

    public async Task<IReadOnlyList<(string Kuerzel, string Name)>> PersonenlisteAsync()
    {
        var antwort = await _instanz.SendeAsync(PersonenApi.Liste("?proSeite=100", Mi));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return PersonenApi.Eintraege(antwort).Select(eintrag => (eintrag["kuerzel"].GetString() ?? "", eintrag["name"].GetString() ?? "")).ToList();
    }

    public Task<IReadOnlyList<Personenzeile>> PersonenMitKuerzelAsync(string kuerzel) =>
        Benutzerbestand.PersonenMitKuerzelAsync(_datenbank.Verbindungszeichenfolge, kuerzel);

    public Task<Apiantwort> LegePersonAnAsync(string cookie, string kuerzel, string name) =>
        _personen.SendeAsync(JsonSerializer.Serialize(new { kuerzel, name, art = "agent" }), cookie);

    public Task<Apiantwort> LegeBenutzerAnAsync(string anmeldename, string kuerzel) => _personen.LegeBenutzerAnAsync(anmeldename, kuerzel);

    public async Task<string> KeyDesSuperadminAsync()
    {
        var antwort = await new ApiKeyApi(_instanz).LegeAnAsync("kuerzelprobe", Superadmin);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        return $"Bearer {Textfeld(antwort, "schluessel")}";
    }

    public Task<Apiantwort> BenutzerlisteAsync() => _instanz.SendeAsync(BenutzerverwaltungApi.Liste("?proSeite=100", Superadmin));

    public Task<Apiantwort> VerlaufAsync(string kuerzel) => _instanz.SendeAsync(BenutzerverwaltungApi.Verlauf(kuerzel, "", Superadmin));

    public Task<Apiantwort> SendeAsync(Apianfrage anfrage) => _instanz.SendeAsync(anfrage);

    public Task<Rohantwort> SendeRohAsync(string methode, string ziel, string? cookie, string? rumpf = null)
    {
        var kopfzeilen = new List<string> { "Accept: application/json" };
        if (cookie is not null)
        {
            kopfzeilen.Add($"Cookie: {cookie}");
        }

        if (rumpf is not null)
        {
            kopfzeilen.Add("Content-Type: application/json");
        }

        return _instanz.SendeRohMitMethodeAsync(methode, ziel, kopfzeilen, rumpf);
    }

    // Roh mit eigenen Kopfzeilen (If-Match in allen Formen, Authorization): Der Treiber kodiert den Kopf auf Wunsch als UTF-8.
    public Task<Rohantwort> SendeRohMitKoepfenAsync(string methode, string ziel, string? cookie, string? rumpf, bool kopfAlsUtf8 = false,
        params string[] kopfzeilen)
    {
        var alle = new List<string> { "Accept: application/json" };
        if (cookie is not null)
        {
            alle.Add($"Cookie: {cookie}");
        }

        var nenntInhaltstyp = kopfzeilen.Any(zeile => zeile.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase));
        if (rumpf is not null && !nenntInhaltstyp)
        {
            alle.Add("Content-Type: application/json");
        }

        alle.AddRange(kopfzeilen);
        return _instanz.SendeRohMitMethodeAsync(methode, ziel, alle, rumpf, kopfAlsUtf8);
    }

    public Task<IReadOnlyDictionary<string, string>> ZustandAsync() => Personenstand.LiesAsync(_datenbank.Verbindungszeichenfolge);

    public Task<int> ZaehleAbgeloesteAsync() => Personenstand.ZaehleAbgeloesteAsync(_datenbank.Verbindungszeichenfolge);

    public Task<Apiantwort> LoescheBenutzerAsync(string kuerzel) => _instanz.SendeAsync(BenutzerverwaltungApi.Loeschen(kuerzel, Superadmin));

    // Ein über die Anwendung angelegter Benutzer steht bis zum eigenen Passwort unter der Passwortpflicht (R00039).
    public async Task<string> SitzungUnterPasswortpflichtAsync(string kuerzel)
    {
        Assert.That((await LegeBenutzerAnAsync(kuerzel, kuerzel)).Status, Is.EqualTo(201));
        return await new PasswortpflichtApi(_instanz).MeldeAnAsync(kuerzel, BenutzerAnlegen.PasswortVonJb);
    }

    public async Task<IReadOnlyList<string>> ProtokollNachDemBeendenAsync()
    {
        await _instanz.BeendeGeordnetAsync();
        return _instanz.Konsolenausgabe().Concat(_instanz.RoheDateizeilen()).ToList();
    }

    public Task<Apiantwort> WerAsync(string cookie) => _instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/wer", Cookie: cookie, Accept: Json));

    public Task<string> MeldeAnAsync(string anmeldename) => EingerichteteInstanz.MeldeAnAsync(_instanz, anmeldename, PersonenApi.EigenesPasswort);

    // Der Superadmin meldet sich mit dem Passwort der Einrichtung an, mi mit dem selbst gesetzten (PersonenApi).
    public async Task<Anmeldeseite> ImBrowserAsync(bool alsSuperadmin, bool dunkel = false, int breite = 1120)
    {
        var seite = await _instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
        try
        {
            await seite.Personen.StellBreiteEinAsync(breite);
            seite.Kuerzel.ZaehleAnfragen();
            await seite.OeffneAsync("/");
            if (alsSuperadmin)
            {
                await seite.MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);
            }
            else
            {
                await seite.MeldeAnAsync("mi", PersonenApi.EigenesPasswort);
            }

            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public static void PruefeAbgewiesen(Apiantwort antwort, int status, string code)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(KuerzelApi.Fehlercode(antwort), Is.EqualTo(code), antwort.Inhalt);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _instanz.BeendeGeordnetAsync();
        }
        finally
        {
            await _instanz.DisposeAsync();
            await _konfiguration.DisposeAsync();
            await _datenbank.DisposeAsync();
        }
    }

    private async Task LegeBoardMitRechtFuerMiAnAsync()
    {
        var board = await new BoardApi(_instanz).LegeAnAsync("Entwicklung", Superadmin);
        Assert.That(board.Status, Is.EqualTo(201), board.Inhalt);
        var recht = await _instanz.SendeAsync(RechteApi.Setze(Board, "mi", RechteApi.Stufe("bearbeiten"), Superadmin));
        Assert.That(recht.Status, Is.EqualTo(200), recht.Inhalt);
    }

    private async Task GegebenEineBeschreibungAsync(Guid aufgabe, string text)
    {
        var antwort = await _instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, $"/api/aufgaben/{aufgabe:D}",
            JsonSerializer.Serialize(new { beschreibung = text, version = 1 }), Json, Mi));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    private static string Textfeld(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).GetString() ?? "";
    }
}
