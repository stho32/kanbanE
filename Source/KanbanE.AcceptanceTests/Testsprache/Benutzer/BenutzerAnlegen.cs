using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal sealed class BenutzerAnlegen : IAsyncDisposable
{
    public const string Jb = "jb";
    public const string NameVonJb = "Jonas Bauer";
    public const string PasswortVonJb = "Startpasswort-2026";
    public const string Mi = "mi";
    public const string PasswortVonMi = "mi-passwort-0815";
    public const string Superadmin = "superadmin";
    private const string Benutzerpfad = "/api/benutzer";
    private const string Sitzungspfad = "/api/sitzung";
    private const string Json = "application/json";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;
    private readonly List<Apiantwort> _antworten = [];
    private readonly List<string> _gesendeteInhalte = [];

    private BenutzerAnlegen(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
    }

    public string CookieDesSuperadmins { get; private set; } = "";

    public IReadOnlyList<Apiantwort> AlleAntworten => _antworten.ToArray();

    public IReadOnlyList<string> AlleGesendetenInhalte => _gesendeteInhalte.ToArray();

    public static async Task<BenutzerAnlegen> GegebenDerAngemeldeteSuperadminUndMiAsync()
    {
        var anlegen = await StarteAsync(async _ => await Task.CompletedTask);
        try
        {
            anlegen.CookieDesSuperadmins = await anlegen.RichteDenSuperadminEinAsync();
            await Benutzeranlage.LegeAnAsync(anlegen._datenbank.Verbindungszeichenfolge, Mi, PasswortVonMi);
            return anlegen;
        }
        catch
        {
            await anlegen.DisposeAsync();
            throw;
        }
    }

    public static async Task<BenutzerAnlegen> GegebenEineDatenbankVorDenPersonenMitEingerichtetemSuperadminAsync()
    {
        return await StarteAsync(datenbank => Altbestand.RichteSuperadminImStandVorDenPersonenEinAsync(datenbank.Verbindungszeichenfolge, SuperadminFestlegen.Beispielpasswort));
    }

    public async Task<Apiantwort> WennDerSuperadminAnlegtAsync(string anmeldename, string kuerzel, string name, string passwort)
    {
        return await SendeAngabenAsync(CookieDesSuperadmins, anmeldename, kuerzel, name, passwort);
    }

    public async Task<Apiantwort> WennDerSuperadminJbAnlegtAsync(string passwort = PasswortVonJb)
    {
        return await WennDerSuperadminAnlegtAsync(Jb, Jb, NameVonJb, passwort);
    }

    public async Task<Apiantwort> WennMiJbAnlegenWillAsync(string passwort = PasswortVonJb)
    {
        var cookieVonMi = await MeldeAnUndHoleCookieAsync(Mi, PasswortVonMi);
        return await SendeAngabenAsync(cookieVonMi, Jb, Jb, NameVonJb, passwort);
    }

    public async Task<Apiantwort> WennOhneSitzungJbAngelegtWerdenSollAsync()
    {
        return await SendeAngabenAsync(null, Jb, Jb, NameVonJb, PasswortVonJb);
    }

    public async Task<Apiantwort> WennMitCookieAngelegtWerdenSollAsync(string? cookie, string anmeldename, string kuerzel, string name, string passwort)
    {
        return await SendeAngabenAsync(cookie, anmeldename, kuerzel, name, passwort);
    }

    public async Task<Apiantwort> WennDerSuperadminDenKoerperSendetAsync(string? inhaltstyp, string inhalt, bool gestueckelt = false)
    {
        return await MerkeAsync(new Apianfrage(HttpMethod.Post, Benutzerpfad, inhalt, inhaltstyp, CookieDesSuperadmins, Gestueckelt: gestueckelt));
    }

    public async Task<Apiantwort> WennMiDenKoerperSendetAsync(string? inhaltstyp, string inhalt, bool gestueckelt = false)
    {
        var cookieVonMi = await MeldeAnUndHoleCookieAsync(Mi, PasswortVonMi);
        return await MerkeAsync(new Apianfrage(HttpMethod.Post, Benutzerpfad, inhalt, inhaltstyp, cookieVonMi, Gestueckelt: gestueckelt));
    }

    public async Task<Apiantwort> WennSichEinBenutzerAnmeldetAsync(string anmeldename, string passwort)
    {
        var inhalt = JsonSerializer.Serialize(new Dictionary<string, string> { ["anmeldename"] = anmeldename, ["passwort"] = passwort });
        return await MerkeAsync(new Apianfrage(HttpMethod.Post, Sitzungspfad, inhalt, Json));
    }

    public async Task<Apiantwort> WerBinIchAsync(string? cookie)
    {
        return await MerkeAsync(new Apianfrage(HttpMethod.Get, "/api/wer", Cookie: cookie));
    }

    public async Task<string> MeldeAnUndHoleCookieAsync(string anmeldename, string passwort)
    {
        var antwort = await WennSichEinBenutzerAnmeldetAsync(anmeldename, passwort);
        var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
        var istAngemeldet = antwort.Status == 200 && cookie is not null;
        if (!istAngemeldet)
        {
            throw new InvalidOperationException($"Die Anmeldung von {anmeldename} antwortete {antwort.Status}: {antwort.Inhalt}");
        }

        return cookie!;
    }

    public async Task<IReadOnlyList<Personenzeile>> PersonenMitKuerzelAsync(string kuerzel)
    {
        return await Benutzerbestand.PersonenMitKuerzelAsync(_datenbank.Verbindungszeichenfolge, kuerzel);
    }

    public async Task<IReadOnlyList<Benutzerzeile>> BenutzerMitAnmeldenameAsync(string anmeldename)
    {
        return await Benutzerbestand.BenutzerMitAnmeldenameAsync(_datenbank.Verbindungszeichenfolge, anmeldename);
    }

    public async Task<int> AnzahlPersonenAsync()
    {
        return await Benutzerbestand.AnzahlPersonenAsync(_datenbank.Verbindungszeichenfolge);
    }

    public async Task<int> AnzahlBenutzerAsync()
    {
        return await Benutzerbestand.AnzahlBenutzerAsync(_datenbank.Verbindungszeichenfolge);
    }

    public async Task<IReadOnlyList<string>> SpaltenDerBenutzerAsync()
    {
        return await Benutzerbestand.SpaltenDerBenutzerAsync(_datenbank.Verbindungszeichenfolge);
    }

    public IReadOnlyList<string> Konsolenausgabe()
    {
        return _instanz.Konsolenausgabe();
    }

    public IReadOnlyList<Protokollzeile> Konsolenprotokoll()
    {
        return _instanz.Konsolenprotokoll();
    }

    public async Task<bool> ProtokollEnthaeltBinnenSekundenAsync(Func<Protokollzeile, bool> gesucht, int sekunden)
    {
        var ende = DateTime.UtcNow.AddSeconds(sekunden);
        while (DateTime.UtcNow < ende)
        {
            if (_instanz.Konsolenprotokoll().Any(gesucht))
            {
                return true;
            }

            await Task.Delay(50);
        }

        return false;
    }

    public static string FehlercodeAus(Apiantwort antwort)
    {
        return SuperadminFestlegen.FehlercodeAus(antwort);
    }

    public static IReadOnlyList<string> FeldnamenAus(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
    }

    public static string TextfeldAus(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var wert = dokument.RootElement.GetProperty(feld).GetString();
        if (wert is null)
        {
            throw new InvalidOperationException($"Das Feld {feld} ist kein Text: {antwort.Inhalt}");
        }

        return wert;
    }

    public static string AngabenAlsJson(string anmeldename, string kuerzel, string name, string passwort)
    {
        var angaben = new Dictionary<string, string>
        {
            ["anmeldename"] = anmeldename,
            ["kuerzel"] = kuerzel,
            ["name"] = name,
            ["passwort"] = passwort
        };
        return JsonSerializer.Serialize(angaben);
    }

    public async ValueTask DisposeAsync()
    {
        await _instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }

    private static async Task<BenutzerAnlegen> StarteAsync(Func<Testdatenbank, Task> bereiteDatenbankVor)
    {
        var port = FreierPort.Ermittle();
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.Schreibe(datenbank.Verbindungszeichenfolge, "127.0.0.1", port);
        try
        {
            await bereiteDatenbankVor(datenbank);
            var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            return new BenutzerAnlegen(datenbank, konfiguration, instanz);
        }
        catch
        {
            await konfiguration.DisposeAsync();
            await datenbank.DisposeAsync();
            throw;
        }
    }

    private async Task<string> RichteDenSuperadminEinAsync()
    {
        var inhalt = JsonSerializer.Serialize(new Dictionary<string, string> { ["passwort"] = SuperadminFestlegen.Beispielpasswort });
        var antwort = await MerkeAsync(new Apianfrage(HttpMethod.Post, SuperadminFestlegen.Einrichtungspfad, inhalt, Json));
        var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
        var istEingerichtet = antwort.Status == 200 && cookie is not null;
        if (!istEingerichtet)
        {
            throw new InvalidOperationException($"Die Einrichtung antwortete {antwort.Status}: {antwort.Inhalt}");
        }

        return cookie!;
    }

    private async Task<Apiantwort> SendeAngabenAsync(string? cookie, string anmeldename, string kuerzel, string name, string passwort)
    {
        var inhalt = AngabenAlsJson(anmeldename, kuerzel, name, passwort);
        return await MerkeAsync(new Apianfrage(HttpMethod.Post, Benutzerpfad, inhalt, Json, cookie));
    }

    private async Task<Apiantwort> MerkeAsync(Apianfrage anfrage)
    {
        if (anfrage.Inhalt is not null)
        {
            lock (_gesendeteInhalte)
            {
                _gesendeteInhalte.Add(anfrage.Inhalt);
            }
        }

        var antwort = await _instanz.SendeAsync(anfrage);
        lock (_antworten)
        {
            _antworten.Add(antwort);
        }

        return antwort;
    }
}
