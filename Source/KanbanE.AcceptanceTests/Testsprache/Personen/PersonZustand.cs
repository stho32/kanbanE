using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

// Testsprache „Person stilllegen und zurückholen“ (R00054, I0134): Ausgangszustand nur über die Wege der Anwendung.
// Ids fallen nicht mit Kürzeln zusammen: sa 1, mi 2, jb 3, entw 4, arch 5, hk 6, tk 7, fuell 8, „7“ 9.
internal sealed class PersonZustand : IAsyncDisposable
{
    public const string Board = "entwicklung";
    public const string Karte = "Login reparieren";
    private const string Json = "application/json";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;
    private readonly PersonenApi _personen;
    private readonly AufgabeApi _aufgaben;
    private readonly Dictionary<string, Guid> _aufgabenJeTitel = [];

    private PersonZustand(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz, string superadmin, string mi, string jb)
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

    public Testinstanz Instanz => _instanz;

    public string Verbindung => _datenbank.Verbindungszeichenfolge;

    public static async Task<PersonZustand> GegebenDieWeltMitAgentenMenschenUndBenutzernAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            TestContext.Out.WriteLine($"Zustands-Testinstanz PID={instanz.ProzessId} Port={instanz.Port} DB={datenbank.Name}");
            var (superadmin, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            var personen = new PersonenApi(instanz, superadmin);
            var mi = await personen.RichteBenutzerEinAsync("mi");
            var jb = await personen.RichteBenutzerEinAsync("jb");
            var welt = new PersonZustand(datenbank, konfiguration, instanz, superadmin, mi, jb);
            await welt.LegePersonenUndKarteAnAsync();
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

    public async Task GegebenEinePersonAsync(string kuerzel, string name, string art)
    {
        var antwort = await _personen.SendeAsync(JsonSerializer.Serialize(new { kuerzel, name, art }), Superadmin);
        PersonenApi.PruefeAngelegt(antwort, kuerzel, name, art);
    }

    // Der Superadmin ändert das Kürzel über den Weg der Anwendung (R00052); die Folgen sind bestätigt.
    public async Task WennDasKuerzelGeaendertWirdAsync(string alt, string neu)
    {
        var antwort = await _instanz.SendeAsync(KuerzelApi.Wechsel(alt, KuerzelApi.Bestaetigt(neu), Superadmin));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public Task<Apiantwort> SendeAsync(Apianfrage anfrage) => _instanz.SendeAsync(anfrage);

    public Task<Apiantwort> SetzeAsync(string kuerzelImPfad, string zustand, string? cookie, string? autorisierung = null, string? herkunft = null) =>
        _instanz.SendeAsync(ZustandApi.Setze(kuerzelImPfad, zustand, cookie, autorisierung, herkunft));

    public Task<Apiantwort> LegeStillAsync(string cookie, string kuerzel) => SetzeAsync(kuerzel, ZustandApi.Stillgelegt, cookie);

    public Task<Apiantwort> HoleZurueckAsync(string cookie, string kuerzel) => SetzeAsync(kuerzel, ZustandApi.Aktiv, cookie);

    public Task<Rohantwort> SendeRohAsync(string methode, string ziel, string? cookie, string? rumpf = null, params string[] kopfzeilen)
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
        return _instanz.SendeRohMitMethodeAsync(methode, ziel, alle, rumpf);
    }

    public Task<Apiantwort> LegeAufgabeAnAsync(string cookie, string titel, params string[] zustaendige) =>
        _aufgaben.LegeAnAsync(cookie, titel, Board, zustaendige);

    public Task<Apiantwort> AendereTitelAsync(string cookie, string titel, string neuerTitel) =>
        _instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, $"/api/aufgaben/{_aufgabenJeTitel[titel]:D}", JsonSerializer.Serialize(new { titel = neuerTitel }), Json, cookie));

    public async Task<IReadOnlyList<string>> ZustaendigeDerKarteAsync(string titel)
    {
        var antwort = await _aufgaben.LiesAsync(Mi, _aufgabenJeTitel[titel].ToString("D"));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("zustaendige").EnumerateArray()
            .Select(zustaendiger => zustaendiger.GetProperty("kuerzel").GetString() ?? "").ToList();
    }

    public async Task<string> KarteGelesenAsync(string titel)
    {
        var antwort = await _aufgaben.LiesAsync(Mi, _aufgabenJeTitel[titel].ToString("D"));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return antwort.Inhalt;
    }

    public async Task<string> BoardGelesenAsync()
    {
        var antwort = await new BoardApi(_instanz).LiesAsync(Board, Mi);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return antwort.Inhalt;
    }

    public async Task<IReadOnlyList<(string Kuerzel, string Zustand)>> ListeAsync(string? cookie, string? autorisierung = null)
    {
        var antwort = await _instanz.SendeAsync(PersonenApi.Liste("?proSeite=100", cookie, autorisierung));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return PersonenApi.Eintraege(antwort)
            .Select(eintrag => (eintrag["kuerzel"].GetString() ?? "", eintrag["zustand"].GetString() ?? "")).ToList();
    }

    public async Task<IReadOnlyList<string>> SucheAsync(string text)
    {
        var antwort = await _instanz.SendeAsync(PersonenApi.Suche($"?q={Uri.EscapeDataString(text)}", Mi));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return PersonenApi.Treffer(antwort).Select(treffer => treffer["kuerzel"].GetString() ?? "").ToList();
    }

    public async Task<(IReadOnlyList<string> Kuerzel, bool Mehr)> SucheMitMehrAsync(string text)
    {
        var antwort = await _instanz.SendeAsync(PersonenApi.Suche($"?q={Uri.EscapeDataString(text)}", Mi));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var kuerzel = PersonenApi.Treffer(antwort).Select(treffer => treffer["kuerzel"].GetString() ?? "").ToList();
        return (kuerzel, dokument.RootElement.GetProperty("mehr").GetBoolean());
    }

    public async Task GegebenEntscheiderAsync(int anzahl)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            await GegebenEinePersonAsync($"es{nummer}", $"Entscheider {nummer:00}", "agent");
        }
    }

    public Task<IReadOnlyDictionary<string, string>> StandAsync() => Zustandsbestand.LiesAsync(Verbindung);

    public Task<string> EreignisseAsync() => Zustandsbestand.EreignisseAsync(Verbindung);

    public Task<string> ZustandDerPersonAsync(string kuerzel) => Zustandsbestand.ZustandDerPersonAsync(Verbindung, kuerzel);

    public Task<string> SpaltenDerEreignistabelleAsync() => Zustandsbestand.SpaltenDerEreignistabelleAsync(Verbindung);

    public async Task<IReadOnlyList<string>> ProtokollNachDemBeendenAsync()
    {
        await _instanz.BeendeGeordnetAsync();
        return _instanz.Konsolenausgabe().Concat(_instanz.RoheDateizeilen()).ToList();
    }

    public async Task GegebenFuellagentenAsync(int anzahl)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            await GegebenEinePersonAsync($"zf{nummer}", $"Zeitfüller {nummer:00}", "agent");
        }
    }

    // Der Superadmin meldet sich mit dem Passwort der Einrichtung an, mi mit dem selbst gesetzten (PersonenApi).
    public async Task<Anmeldeseite> ImBrowserAsync(bool alsSuperadmin, bool dunkel = false, int breite = 1120)
    {
        var seite = await _instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
        try
        {
            await seite.Personen.StellBreiteEinAsync(breite);
            await seite.Zustand.ZaehleAnfragenAsync();
            await seite.OeffneAsync("/");
            if (alsSuperadmin)
            {
                await seite.MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);
            }
            else
            {
                await seite.MeldeAnAsync("mi", PersonenApi.EigenesPasswort);
            }

            await seite.Personen.OeffneUeberKontomenueAsync();
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task<string> KeyAsync(string cookie, string name)
    {
        var antwort = await new ApiKeyApi(_instanz).LegeAnAsync(name, cookie);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return $"Bearer {dokument.RootElement.GetProperty("schluessel").GetString()}";
    }

    // Ein über die Anwendung angelegter Benutzer steht bis zum eigenen Passwort unter der Passwortpflicht (R00039).
    public async Task<string> SitzungUnterPasswortpflichtAsync(string kuerzel)
    {
        Assert.That((await _personen.LegeBenutzerAnAsync(kuerzel, kuerzel)).Status, Is.EqualTo(201));
        return await new PasswortpflichtApi(_instanz).MeldeAnAsync(kuerzel, BenutzerAnlegen.PasswortVonJb);
    }

    public static void PruefeAbgewiesen(Apiantwort antwort, int status, string code)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(ZustandApi.Fehlercode(antwort), Is.EqualTo(code), antwort.Inhalt);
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

    private async Task LegePersonenUndKarteAnAsync()
    {
        var board = await new BoardApi(_instanz).LegeAnAsync("Entwicklung", Superadmin);
        Assert.That(board.Status, Is.EqualTo(201), board.Inhalt);
        Assert.That((await _instanz.SendeAsync(RechteApi.Setze(Board, "mi", RechteApi.Stufe("bearbeiten"), Superadmin))).Status, Is.EqualTo(200));
        Assert.That((await _instanz.SendeAsync(RechteApi.Setze(Board, "jb", RechteApi.Stufe("eingeladen"), Superadmin))).Status, Is.EqualTo(200));
        await GegebenEinePersonAsync("entw", "Entwickler", "agent");
        await GegebenEinePersonAsync("arch", "Architekt", "agent");
        await GegebenEinePersonAsync("hk", "Hanna Kurz", "human");
        await LegeGeloeschtenBenutzerTkAnAsync();
        await Personenverzeichnisbestand.BenenneAsync(Verbindung, "tk", "Tom Klein");
        await Personenverzeichnisbestand.BenenneAsync(Verbindung, "jb", "Jonas Bauer");
        await GegebenEinePersonAsync("fuell", "Füllperson", "agent");
        await GegebenEinePersonAsync("7", "Sieben", "agent");
        var karte = await LegeAufgabeAnAsync(Mi, Karte, "entw", "hk");
        Assert.That(karte.Status, Is.EqualTo(201), karte.Inhalt);
        using var dokument = JsonDocument.Parse(karte.Inhalt);
        _aufgabenJeTitel[Karte] = Guid.Parse(dokument.RootElement.GetProperty("id").GetString()!);
    }

    private async Task LegeGeloeschtenBenutzerTkAnAsync()
    {
        Assert.That((await _personen.LegeBenutzerAnAsync("tk", "tk")).Status, Is.EqualTo(201));
        var geloescht = await _instanz.SendeAsync(BenutzerverwaltungApi.Loeschen("tk", Superadmin));
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
    }
}
