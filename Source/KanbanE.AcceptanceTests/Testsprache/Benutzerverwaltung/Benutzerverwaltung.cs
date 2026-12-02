using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung;

internal sealed partial class Benutzerverwaltung : IAsyncDisposable
{
    public const string Mi = "mi";
    public const string PasswortVonMi = "mi-passwort-0815";
    public const string PasswortVonJb = "Startpasswort-2026";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;
    private readonly List<Apianfrage> _anfragen = [];

    private Benutzerverwaltung(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
    }

    public string CookieDesSuperadmins { get; private set; } = "";

    public string CookieVonMi { get; private set; } = "";

    public IReadOnlyList<Apianfrage> GesendeteAnfragen => _anfragen.ToArray();

    public static async Task<Benutzerverwaltung> GegebenEineEingerichteteInstanzMitMiAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        Benutzerverwaltung? verwaltung = null;
        try
        {
            var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            verwaltung = new Benutzerverwaltung(datenbank, konfiguration, instanz);
            var (cookie, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            verwaltung.CookieDesSuperadmins = cookie;
            await Benutzeranlage.LegeAnAsync(datenbank.Verbindungszeichenfolge, Mi, PasswortVonMi);
            verwaltung.CookieVonMi = await EingerichteteInstanz.MeldeAnAsync(instanz, Mi, PasswortVonMi);
            return verwaltung;
        }
        catch
        {
            if (verwaltung is not null)
            {
                await verwaltung.DisposeAsync();
            }
            else
            {
                await konfiguration.DisposeAsync();
                await datenbank.DisposeAsync();
            }

            throw;
        }
    }

    public async Task GegebenDieBenutzerAsync(params Verzeichniseintrag[] eintraege)
    {
        await Verzeichnisanlage.LegeAnAsync(_datenbank.Verbindungszeichenfolge, eintraege);
    }

    public async Task GegebenNummerierteBenutzerAsync(string namenspraefix, string kuerzelpraefix, int anzahl)
    {
        var eintraege = Enumerable.Range(1, anzahl)
            .Select(nummer => new Verzeichniseintrag($"{kuerzelpraefix}{nummer}", $"{namenspraefix} {nummer:00}", $"{kuerzelpraefix}.login{nummer}"));
        await Verzeichnisanlage.LegeAnAsync(_datenbank.Verbindungszeichenfolge, eintraege);
    }

    public async Task<Apiantwort> WennDerSuperadminJbAnlegtAsync(string passwort = PasswortVonJb)
    {
        var inhalt = BenutzerAnlegen.AngabenAlsJson("jb", "jb", "Jonas Bauer", passwort);
        return await SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg, inhalt, "application/json", CookieDesSuperadmins));
    }

    public Task<Apiantwort> WennDerSuperadminDieListeLiestAsync(string abfrage = "") =>
        SendeAsync(BenutzerverwaltungApi.Liste(abfrage, CookieDesSuperadmins));

    public Task<Apiantwort> WennMiDieListeLiestAsync(string abfrage = "", IReadOnlyList<KeyValuePair<string, string>>? koepfe = null) =>
        SendeAsync(BenutzerverwaltungApi.Liste(abfrage, CookieVonMi, koepfe));

    public Task<Apiantwort> WennMitCookieDieListeGelesenWirdAsync(string? cookie, string abfrage = "") =>
        SendeAsync(BenutzerverwaltungApi.Liste(abfrage, cookie));

    public Task<Apiantwort> WennMiSuchtAsync(string abfrage) => SendeAsync(BenutzerverwaltungApi.Suche(abfrage, CookieVonMi));

    public Task<Apiantwort> WennDerSuperadminSuchtAsync(string abfrage) => SendeAsync(BenutzerverwaltungApi.Suche(abfrage, CookieDesSuperadmins));

    public Task<Apiantwort> WennMitCookieGesuchtWirdAsync(string? cookie, string abfrage) => SendeAsync(BenutzerverwaltungApi.Suche(abfrage, cookie));

    public async Task<(string Mi, string Superadmin)> GegebenKeysVonMiUndDemSuperadminAsync()
    {
        var api = new ApiKeyApi(_instanz);
        var keyVonMi = await LegeKeyAnAsync(api, "key-von-mi", CookieVonMi);
        var keyDesSuperadmins = await LegeKeyAnAsync(api, "key-des-superadmins", CookieDesSuperadmins);
        return ($"Bearer {keyVonMi}", $"Bearer {keyDesSuperadmins}");
    }

    public Task<Apiantwort> WennMitKeyDieListeGelesenWirdAsync(string autorisierung, string? cookie = null) =>
        SendeAsync(new Apianfrage(HttpMethod.Get, BenutzerverwaltungApi.Listenweg, Cookie: cookie, Accept: "application/json", Autorisierung: autorisierung));

    public Task<Apiantwort> WennMitKeyGesuchtWirdAsync(string autorisierung, string abfrage, string? cookie = null) =>
        SendeAsync(new Apianfrage(HttpMethod.Get, BenutzerverwaltungApi.Suchweg + abfrage, Cookie: cookie, Accept: "application/json", Autorisierung: autorisierung));

    public static string ErfundenerKey(string autorisierung)
    {
        var anderesZeichen = autorisierung[11] == 'A' ? 'B' : 'A';
        return autorisierung[..11] + anderesZeichen + autorisierung[12..];
    }

    private static async Task<string> LegeKeyAnAsync(ApiKeyApi api, string name, string cookie)
    {
        var angelegt = await api.LegeAnAsync(name, cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return BenutzerAnlegen.TextfeldAus(angelegt, "schluessel");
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

    public async Task<IReadOnlyList<Protokollzeile>> ProtokollNachAbweisungenAsync(int erwarteteAbweisungen)
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende)
        {
            var zeilen = _instanz.Konsolenprotokoll();
            var abweisungen = zeilen.Count(zeile => zeile.Ereignis == "benutzer.verwaltung-abgewiesen");
            if (abweisungen >= erwarteteAbweisungen)
            {
                return zeilen;
            }

            await Task.Delay(50);
        }

        return _instanz.Konsolenprotokoll();
    }

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(bool alsSuperadmin, bool dunkel = false, int breite = 1120, bool mitRueckwaertsCache = false)
    {
        var seite = await _instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel, mitRueckwaertsCache));
        try
        {
            await seite.Signale.StellBreiteEinAsync(breite);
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

    public async Task<int> AnmeldestatusAsync(string anmeldename, string passwort)
    {
        var inhalt = System.Text.Json.JsonSerializer.Serialize(new { anmeldename, passwort });
        var antwort = await _instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", inhalt, "application/json"));
        return antwort.Status;
    }

    public Task<IReadOnlyList<Benutzerzeile>> BenutzerMitAnmeldenameAsync(string anmeldename) =>
        Benutzerbestand.BenutzerMitAnmeldenameAsync(_datenbank.Verbindungszeichenfolge, anmeldename);

    public Task<int> AnzahlBenutzerAsync() => Benutzerbestand.AnzahlBenutzerAsync(_datenbank.Verbindungszeichenfolge);

    public IReadOnlyList<string> Konsolenausgabe() => _instanz.Konsolenausgabe();

    public IReadOnlyList<string> RoheDateizeilen() => _instanz.RoheDateizeilen();

    public async ValueTask DisposeAsync()
    {
        await _instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }
}
