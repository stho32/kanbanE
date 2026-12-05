using System.Diagnostics;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal sealed class AnmeldenUndAbmelden : IAsyncDisposable
{
    public const string Mi = "mi";
    public const string PasswortVonMi = "mi-passwort-0815";
    public const string FremdeHerkunft = "https://fremd.example";
    private const string Sitzungspfad = "/api/sitzung";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private Testinstanz _instanz;
    private readonly string _cookieDesSuperadmins;
    private readonly List<Apiantwort> _antworten = [];
    private readonly List<string> _gesendeteInhalte = [];
    private readonly Lock _merken = new();

    private AnmeldenUndAbmelden(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz, string cookieDesSuperadmins)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
        _cookieDesSuperadmins = cookieDesSuperadmins;
    }

    public string EigeneHerkunft => _instanz.Adresse;

    public string CookieDesSuperadmins => _cookieDesSuperadmins;

    internal Testinstanz Instanz => _instanz;

    internal Testkonfiguration Konfiguration => _konfiguration;

    internal string TestdatenbankVerbindung => _datenbank.Verbindungszeichenfolge;

    public IReadOnlyList<Apiantwort> AlleAntworten => LiesUnterSperre(_antworten);

    public IReadOnlyList<string> AlleGesendetenInhalte => LiesUnterSperre(_gesendeteInhalte);

    public static Task<AnmeldenUndAbmelden> GegebenMiMitPasswortAsync(string? logStufe = null, IReadOnlyDictionary<string, string>? umgebung = null) =>
        GegebenBenutzerMitPasswortAsync(Mi, Mi, logStufe, umgebung);

    public static async Task<AnmeldenUndAbmelden> GegebenBenutzerMitPasswortAsync(string anmeldename, string kuerzel,
        string? logStufe = null, IReadOnlyDictionary<string, string>? umgebung = null, string superadminPasswort = SuperadminFestlegen.Beispielpasswort)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logStufe: logStufe);
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, umgebung, null);
            var (cookie, _) = await EingerichteteInstanz.RichteEinAsync(instanz, superadminPasswort);
            await Benutzeranlage.LegeAnAsync(datenbank.Verbindungszeichenfolge, anmeldename, kuerzel, PasswortVonMi);
            return new AnmeldenUndAbmelden(datenbank, konfiguration, instanz, cookie);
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

    public static async Task<AnmeldenUndAbmelden> GegebenMiMitEntwicklungUndPrivatVorDemUpgradeAsync(string anmeldenameJb, string passwortJb)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        Testinstanz? instanz = null;
        try
        {
            await Altbestand.RichteMiMitEntwicklungUndPrivatImStandVorBoardAnsehenEinAsync(datenbank.Verbindungszeichenfolge,
                SuperadminFestlegen.Beispielpasswort, PasswortVonMi, anmeldenameJb, passwortJb);
            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            var cookie = await EingerichteteInstanz.VervollstaendigeBestandAsync(instanz);
            return new AnmeldenUndAbmelden(datenbank, konfiguration, instanz, cookie);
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

    public async Task<Apiantwort> WennSichEinClientAnmeldetAsync(string anmeldename, string passwort, string? cookie = null, string? herkunft = null, string? abrufStelle = null)
    {
        var inhalt = JsonSerializer.Serialize(new Dictionary<string, string> { ["anmeldename"] = anmeldename, ["passwort"] = passwort });
        return await MerkeAsync(new Apianfrage(HttpMethod.Post, Sitzungspfad, inhalt, "application/json", cookie, herkunft, abrufStelle));
    }

    public async Task<Apiantwort> WennDieAnmeldungMitInhaltGesendetWirdAsync(string? inhaltstyp, string inhalt)
    {
        return await MerkeAsync(new Apianfrage(HttpMethod.Post, Sitzungspfad, inhalt, inhaltstyp));
    }

    public async Task<string> GegebenMiIstAngemeldetAsync()
    {
        var antwort = await WennSichEinClientAnmeldetAsync(Mi, PasswortVonMi);
        var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
        if (antwort.Status != 200 || cookie is null)
        {
            throw new InvalidOperationException($"Die Anmeldung von mi antwortete {antwort.Status}: {antwort.Inhalt}");
        }

        return cookie;
    }

    // Beendet das Programm geordnet und startet es mit derselben Datenbank, Konfiguration und demselben Port neu; Sitzungen und Zustand liegen in der Datenbank.
    internal async Task StarteNeuAsync()
    {
        var port = _instanz.Port;
        if (!OperatingSystem.IsWindows())
        {
            await _instanz.BeendeGeordnetAsync();
        }

        await _instanz.DisposeAsync();
        _instanz = await Testinstanz.StarteAsync(_konfiguration, port, null, null);
    }

    internal Task LegeBenutzerAnAsync(string name, string passwort, string? kuerzel = null) =>
        Benutzeranlage.LegeAnAsync(_datenbank.Verbindungszeichenfolge, name, kuerzel ?? name, passwort);

    internal Task<Apiantwort> SendeUndMerkeAsync(Apianfrage anfrage) => MerkeAsync(anfrage);

    public async Task<Apiantwort> WennSichEinClientAbmeldetAsync(string? cookie, string? herkunft = null)
    {
        return await MerkeAsync(new Apianfrage(HttpMethod.Delete, Sitzungspfad, Cookie: cookie, Herkunft: herkunft));
    }

    public async Task<Apiantwort> WerBinIchAsync(string? cookie)
    {
        return await WennEinClientRuftAsync("GET", "/api/wer", cookie);
    }

    public async Task<Apiantwort> WennEinClientRuftAsync(string methode, string pfad, string? cookie = null)
    {
        return await MerkeAsync(new Apianfrage(new HttpMethod(methode), pfad, Cookie: cookie));
    }

    public async Task<TimeSpan> MissDieAnmeldungAsync(string anmeldename, string passwort)
    {
        var uhr = Stopwatch.StartNew();
        await WennSichEinClientAnmeldetAsync(anmeldename, passwort);
        return uhr.Elapsed;
    }

    public IReadOnlyList<Apiweg> RegistrierteApiWege()
    {
        var wegzeilen = _instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt");
        return wegzeilen.Select(Apiweg.AusProtokollzeile).Distinct().ToList();
    }

    public IReadOnlyList<string> Konsolenausgabe()
    {
        return _instanz.Konsolenausgabe();
    }

    public async Task<Anmeldeseite> WennEinMenschDieOberflaecheOeffnetAsync(string pfad, Darstellung? darstellung = null)
    {
        var seite = await _instanz.StarteAnmeldeseiteAsync(darstellung);
        await seite.OeffneAsync(pfad);
        return seite;
    }

    public async Task<Anmeldeseite> WennEinMenschNachDemUpdateMitAlterEinrichtungsdateiImCacheOeffnetAsync(string pfad)
    {
        var seite = await _instanz.StarteAnmeldeseiteAsync();
        await seite.SpieleEinrichtungsdateiAusDemCacheAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Testdaten", "einrichtung-aus-i0012.js")));
        await seite.OeffneAsync(pfad);
        return seite;
    }

    public IReadOnlyList<Protokollzeile> Konsolenprotokoll()
    {
        return _instanz.Konsolenprotokoll();
    }

    public IReadOnlyList<Protokollzeile> Dateiprotokoll()
    {
        return _instanz.Dateiprotokoll();
    }

    public IReadOnlyList<string> RoheDateizeilen()
    {
        return _instanz.RoheDateizeilen();
    }

    public async Task BeendeGeordnetAsync()
    {
        await _instanz.BeendeGeordnetAsync();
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

    public async ValueTask DisposeAsync()
    {
        await _instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }

    private async Task<Apiantwort> MerkeAsync(Apianfrage anfrage)
    {
        if (anfrage.Inhalt is not null)
        {
            lock (_merken)
            {
                _gesendeteInhalte.Add(anfrage.Inhalt);
            }
        }

        var antwort = await _instanz.SendeAsync(anfrage);
        lock (_merken)
        {
            _antworten.Add(antwort);
        }

        return antwort;
    }

    private T[] LiesUnterSperre<T>(List<T> liste)
    {
        lock (_merken)
        {
            return liste.ToArray();
        }
    }
}

internal sealed record Apiweg(string Methode, string Pfad, string Anonym)
{
    public static Apiweg AusProtokollzeile(Protokollzeile zeile)
    {
        return new Apiweg(zeile.Text("methode") ?? "", zeile.Text("pfad") ?? "", zeile.Text("anonym") ?? "");
    }

    public override string ToString()
    {
        return $"{Methode} {Pfad}";
    }
}
