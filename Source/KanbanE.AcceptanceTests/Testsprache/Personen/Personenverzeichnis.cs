using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

internal sealed class Personenverzeichnis : IAsyncDisposable
{
    public const string Mi = "mi";
    public const string PasswortVonMi = "mi-passwort-0815";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;
    private readonly List<Apianfrage> _anfragen = [];
    private readonly Dictionary<string, string> _boardKurznamen = [];

    private Personenverzeichnis(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
    }

    public string CookieDesSuperadmins { get; private set; } = "";

    public string CookieVonMi { get; private set; } = "";

    public IReadOnlyList<Apianfrage> GesendeteAnfragen => _anfragen.ToArray();

    // Titel → Kurzname der Boards, die der Test angelegt hat.
    public IReadOnlyDictionary<string, string> BoardKurznamen => _boardKurznamen;

    public Testinstanz Instanz => _instanz;

    public static async Task<Personenverzeichnis> GegebenEineEingerichteteInstanzMitMiAsync(string? logStufe = null)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logStufe: logStufe);
        Personenverzeichnis? verzeichnis = null;
        try
        {
            var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            TestContext.Out.WriteLine($"Personenverzeichnis-Testinstanz PID={instanz.ProzessId} Port={instanz.Port} DB={datenbank.Name}");
            verzeichnis = new Personenverzeichnis(datenbank, konfiguration, instanz);
            var (cookie, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            verzeichnis.CookieDesSuperadmins = cookie;
            await Benutzeranlage.LegeAnAsync(datenbank.Verbindungszeichenfolge, Mi, PasswortVonMi);
            await Personenverzeichnisbestand.BenenneAsync(datenbank.Verbindungszeichenfolge, Mi, "Mira Imhof");
            verzeichnis.CookieVonMi = await EingerichteteInstanz.MeldeAnAsync(instanz, Mi, PasswortVonMi);
            return verzeichnis;
        }
        catch
        {
            if (verzeichnis is not null)
            {
                await verzeichnis.DisposeAsync();
            }
            else
            {
                await konfiguration.DisposeAsync();
                await datenbank.DisposeAsync();
            }

            throw;
        }
    }

    public Task GegebenDiePersonenAsync(params Verzeichnisperson[] personen) =>
        Personenverzeichnisbestand.LegeAnAsync(_datenbank.Verbindungszeichenfolge, personen);

    // Die Personen entstehen über den Weg der Anwendung (POST /api/personen als Mi), nicht durch einen Eingriff in die Tabelle.
    public async Task GegebenDiePersonenUeberDieAnwendungAsync(params Verzeichnisperson[] personen)
    {
        foreach (var person in personen)
        {
            var inhalt = JsonSerializer.Serialize(new { kuerzel = person.Kuerzel, name = person.Name, art = person.Art });
            var antwort = await SendeAsync(new Apianfrage(HttpMethod.Post, PersonenApi.Listenweg, inhalt, "application/json", CookieVonMi));
            PersonenApi.PruefeAngelegt(antwort, person.Kuerzel, person.Name, person.Art);
        }
    }

    public const string Altsystem = "Altsystem";
    public const string Archiv = "Archiv <b>2019</b>";
    public const string Entwicklung = "Entwicklung";

    // `al` meldet sich an, ersetzt sein vergebenes Passwort und legt „Altsystem“ und das Archiv an; `mi` legt „Entwicklung“ an und macht `al` zur Administratorin.
    public async Task GegebenDieBoardsVonAlAsync(params string[] weitereTitel)
    {
        var cookieVonAl = await new PasswortpflichtApi(_instanz).MeldeAnUndErsetzeDasVergebenePasswortAsync("alind", BenutzerAnlegen.PasswortVonJb, PersonenApi.EigenesPasswort);
        await LegeBoardAnAsync(Altsystem, cookieVonAl);
        await LegeBoardAnAsync(Archiv, cookieVonAl);
        foreach (var titel in weitereTitel)
        {
            await LegeBoardAnAsync(titel, cookieVonAl);
        }

        await LegeBoardAnAsync(Entwicklung, CookieVonMi);
        var recht = await SendeAsync(RechteApi.Setze(_boardKurznamen[Entwicklung], "al", RechteApi.Stufe("administrator"), CookieVonMi));
        Assert.That(recht.Status, Is.EqualTo(200), recht.Inhalt);
    }

    public async Task GegebenJbAlsAdministratorAsync(string boardTitel)
    {
        var recht = await SendeAsync(RechteApi.Setze(_boardKurznamen[boardTitel], "jb", RechteApi.Stufe("administrator"), CookieDesSuperadmins));
        Assert.That(recht.Status, Is.EqualTo(200), recht.Inhalt);
    }

    // Ein Eingriff in die Test-Datenbank für Stände, die kein Weg der Anwendung erzeugt (ein gelöschtes Board).
    public async Task GegebenGeloeschtAsync(string boardTitel)
    {
        await Personenverzeichnisbestand.LegeBoardGeloeschtAsync(_datenbank.Verbindungszeichenfolge, _boardKurznamen[boardTitel]);
    }

    private async Task LegeBoardAnAsync(string titel, string cookie)
    {
        var antwort = await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", JsonSerializer.Serialize(new { titel }), "application/json", cookie));
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        _boardKurznamen[titel] = dokument.RootElement.GetProperty("slug").GetString() ?? "";
    }

    public async Task GegebenStillgelegtAsync(string kuerzel)
    {
        var antwort = await SendeAsync(ZustandApi.Setze(kuerzel, ZustandApi.Stillgelegt, CookieDesSuperadmins));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    // Ein Benutzer über den Weg der Anwendung, mit dem Namen, den der Test braucht (auch Markup); der Superadmin legt ihn an.
    public async Task GegebenEinBenutzerMitNameAsync(string anmeldename, string kuerzel, string name)
    {
        var inhalt = BenutzerAnlegen.AngabenAlsJson(anmeldename, kuerzel, name, BenutzerAnlegen.PasswortVonJb);
        var antwort = await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/benutzer", inhalt, "application/json", CookieDesSuperadmins));
        PersonenApi.PruefeBenutzerAngelegt(antwort);
    }

    // Der Superadmin steht unter der Passwortpflicht, seine Sitzung bleibt: so erreicht der Test die Abweisung „Passwort wechseln“ an den Verwaltungswegen.
    public Task GegebenDieWechselpflichtBeimSuperadminAsync() =>
        Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(_datenbank.Verbindungszeichenfolge, "superadmin");

    public Task BenenneAsync(string kuerzel, string name) =>
        Personenverzeichnisbestand.BenenneAsync(_datenbank.Verbindungszeichenfolge, kuerzel, name);

    public Task GegebenNummeriertePersonenAsync(string namenspraefix, string kuerzelpraefix, int anzahl, string art) =>
        Personenverzeichnisbestand.LegeAnAsync(_datenbank.Verbindungszeichenfolge,
            Personenverzeichnisbestand.Nummeriert(namenspraefix, kuerzelpraefix, anzahl, art));

    public async Task Gegeben45PersonenAsync()
    {
        await GegebenDiePersonenAsync(new("arch", "Architekt", "agent"), new("entw", "Entwickler", "agent"), new("plan", "Planer", "agent"));
        await GegebenNummeriertePersonenAsync("Person", "p", 40, "human");
    }

    public async Task GegebenDieKollegenAsync()
    {
        await GegebenDiePersonenAsync(new("jb", "Jonas Bauer", "human", "jonas.bauer"), new("jk", "Julia Kern", "human"),
            new("ma", "Maja Roth", "human"), new("am", "Amara Hoff", "human"));
    }

    public Task<Apiantwort> WennMiDieListeLiestAsync(string abfrage = "") => SendeAsync(PersonenApi.Liste(abfrage, CookieVonMi));

    public Task<Apiantwort> WennDerSuperadminDieListeLiestAsync(string abfrage = "") =>
        SendeAsync(PersonenApi.Liste(abfrage, CookieDesSuperadmins));

    public Task<Apiantwort> WennMitCookieDieListeGelesenWirdAsync(string? cookie, string abfrage = "") =>
        SendeAsync(PersonenApi.Liste(abfrage, cookie));

    public Task<Apiantwort> WennMiSuchtAsync(string abfrage) => SendeAsync(PersonenApi.Suche(abfrage, CookieVonMi));

    public Task<Apiantwort> WennDerSuperadminSuchtAsync(string abfrage) => SendeAsync(PersonenApi.Suche(abfrage, CookieDesSuperadmins));

    public Task<Apiantwort> WennMitCookieGesuchtWirdAsync(string? cookie, string abfrage) => SendeAsync(PersonenApi.Suche(abfrage, cookie));

    public Task<Apiantwort> WennMitKeyDieListeGelesenWirdAsync(string autorisierung, string abfrage = "", string? cookie = null) =>
        SendeAsync(PersonenApi.Liste(abfrage, cookie, autorisierung));

    public Task<Apiantwort> WennMitKeyGesuchtWirdAsync(string autorisierung, string abfrage, string? cookie = null) =>
        SendeAsync(PersonenApi.Suche(abfrage, cookie, autorisierung));

    public async Task<Apiantwort> WennMitKeyAngelegtWirdAsync(string autorisierung, string? cookie)
    {
        // R00103 K15: mit Key nur Agenten; einen Menschen ohne Konto legt nur die Sitzung an.
        var inhalt = JsonSerializer.Serialize(new { kuerzel = "keyperson", name = "Per Key", art = "human" });
        return await SendeAsync(new Apianfrage(HttpMethod.Post, PersonenApi.Listenweg, inhalt, "application/json", cookie, Autorisierung: autorisierung));
    }

    public async Task<(string Mi, string Superadmin)> GegebenKeysVonMiUndDemSuperadminAsync()
    {
        var api = new ApiKeyApi(_instanz);
        var keyVonMi = await LegeKeyAnAsync(api, "key-von-mi", CookieVonMi);
        var keyDesSuperadmins = await LegeKeyAnAsync(api, "key-des-superadmins", CookieDesSuperadmins);
        return ($"Bearer {keyVonMi}", $"Bearer {keyDesSuperadmins}");
    }

    public static string ErfundenerKey(string autorisierung)
    {
        var anderesZeichen = 'A';
        if (autorisierung[11] == 'A')
        {
            anderesZeichen = 'B';
        }

        return autorisierung[..11] + anderesZeichen + autorisierung[12..];
    }

    public async Task<Apiantwort> SendeAsync(Apianfrage anfrage)
    {
        lock (_anfragen)
        {
            _anfragen.Add(anfrage);
        }

        return await _instanz.SendeAsync(anfrage);
    }

    public async Task<string> MeldeMiAbUndHoleAltesCookieAsync()
    {
        var cookie = await EingerichteteInstanz.MeldeAnAsync(_instanz, Mi, PasswortVonMi);
        await _instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/sitzung", Cookie: cookie));
        return cookie;
    }

    public Task<Rohantwort> SendeRohAsync(string pfad, params string[] kopfzeilen) => _instanz.SendeRohAsync(pfad, kopfzeilen);

    public async Task<(int Personen, int Benutzer, int Sitzungen)> ZaehleBestandAsync()
    {
        var verbindung = _datenbank.Verbindungszeichenfolge;
        return (await Personenverzeichnisbestand.AnzahlAsync(verbindung, "Person"), await Personenverzeichnisbestand.AnzahlAsync(verbindung, "Benutzer"),
            await Personenverzeichnisbestand.AnzahlAsync(verbindung, "Sitzung"));
    }

    public async Task<IReadOnlyList<Protokollzeile>> ProtokollNachAsync(string ereignis, int erwarteteAnzahl)
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende)
        {
            var zeilen = _instanz.Konsolenprotokoll();
            var anzahl = zeilen.Count(zeile => zeile.Ereignis == ereignis);
            if (anzahl >= erwarteteAnzahl)
            {
                return zeilen;
            }

            await Task.Delay(50);
        }

        return _instanz.Konsolenprotokoll();
    }

    public async Task<IReadOnlyList<string>> RoheProtokollzeilenNachDemBeendenAsync()
    {
        await _instanz.BeendeGeordnetAsync();
        return _instanz.Konsolenausgabe().Concat(_instanz.RoheDateizeilen()).ToArray();
    }

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(bool alsSuperadmin = false, bool dunkel = false, int breite = 1120, bool mitRueckwaertsCache = false)
    {
        var seite = await _instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel, mitRueckwaertsCache));
        try
        {
            await seite.Personen.StellBreiteEinAsync(breite);
            if (mitRueckwaertsCache)
            {
                await seite.Benutzer.BeobachteWiederherstellungAusDemCacheAsync();
            }

            await seite.OeffneAsync("/");
            if (alsSuperadmin)
            {
                await seite.MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);
            }
            else
            {
                await seite.MeldeAnAsync(Mi, PasswortVonMi);
            }

            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task<Anmeldeseite> OeffneBrowserOhneAnmeldungAsync(string pfad)
    {
        var seite = await _instanz.StarteAnmeldeseiteAsync(Darstellung.Desktop);
        try
        {
            await seite.OeffneAsync(pfad);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task<IReadOnlyList<(int Status, string Code)>> FehlercodesDesAnlegensAsync(bool mitAnmeldung = false)
    {
        var antwort = await _instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/openapi.json", Cookie: CookieVonMi, Accept: "application/json"));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var weg = PersonenApi.Listenweg;
        if (mitAnmeldung)
        {
            weg = "/api/benutzer";
        }

        var antworten = dokument.RootElement.GetProperty("paths").GetProperty(weg).GetProperty("post").GetProperty("responses");
        var codes = new List<(int Status, string Code)>();
        foreach (var eintrag in antworten.EnumerateObject())
        {
            var status = int.Parse(eintrag.Name, System.Globalization.CultureInfo.InvariantCulture);
            var istAbweisung = status >= 400;
            if (!istAbweisung)
            {
                continue;
            }

            foreach (var code in (eintrag.Value.GetProperty("description").GetString() ?? "").Split(" | "))
            {
                codes.Add((status, code));
            }
        }

        return codes;
    }

    // Was die Beschreibung der Instanz zum Listen-GET nennt: die Namen der Abfrageparameter und die Fehlercodes der 400-Antwort.
    public async Task<(IReadOnlyList<string> Parameter, IReadOnlyList<string> Fehlercodes)> BeschreibungDerListeAsync()
    {
        var antwort = await _instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/openapi.json", Cookie: CookieVonMi, Accept: "application/json"));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var lesen = dokument.RootElement.GetProperty("paths").GetProperty(PersonenApi.Listenweg).GetProperty("get");
        var parameter = lesen.GetProperty("parameters").EnumerateArray().Select(eintrag => eintrag.GetProperty("name").GetString() ?? "").ToList();
        var beschreibung = lesen.GetProperty("responses").GetProperty("400").GetProperty("description").GetString() ?? "";
        return (parameter, beschreibung.Split(" | "));
    }

    public Task<IReadOnlyList<Personenzeile>> PersonenMitKuerzelAsync(string kuerzel) =>
        Benutzerbestand.PersonenMitKuerzelAsync(_datenbank.Verbindungszeichenfolge, kuerzel);

    public IReadOnlyList<string> RoheProtokollzeilen() => _instanz.Konsolenausgabe().Concat(_instanz.RoheDateizeilen()).ToArray();

    public async ValueTask DisposeAsync()
    {
        await _instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }

    private static async Task<string> LegeKeyAnAsync(ApiKeyApi api, string name, string cookie)
    {
        var angelegt = await api.LegeAnAsync(name, cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return BenutzerAnlegen.TextfeldAus(angelegt, "schluessel");
    }
}
