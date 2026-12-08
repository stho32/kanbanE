using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal sealed class SuperadminFestlegen : IAsyncDisposable
{
    public const string Beispielpasswort = "korrekt-pferd-42";
    public const string Einrichtungspfad = "/api/einrichtung/superadmin";
    private const string Sitzungscookie = "__Host-kanbanE-sitzung";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private Testinstanz _instanz;
    private readonly List<Apiantwort> _antworten = [];
    private readonly List<string> _gesendeteInhalte = [];

    private SuperadminFestlegen(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
    }

    public Testinstanz Instanz => _instanz;

    internal string Verbindungszeichenfolge => _datenbank.Verbindungszeichenfolge;

    internal string Datenbankname => _datenbank.Name;

    internal Testkonfiguration Konfiguration => _konfiguration;

    public IReadOnlyList<Apiantwort> AlleAntworten => _antworten.ToArray();

    public IReadOnlyList<string> AlleGesendetenInhalte => _gesendeteInhalte.ToArray();

    public static async Task<SuperadminFestlegen> GegebenEineLeereDatenbankAsync(string? logStufe = null)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logStufe: logStufe);
        try
        {
            var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            return new SuperadminFestlegen(datenbank, konfiguration, instanz);
        }
        catch
        {
            await konfiguration.DisposeAsync();
            await datenbank.DisposeAsync();
            throw;
        }
    }

    public static async Task<SuperadminFestlegen> GegebenEinSuperadminMitBeispielpasswortAsync(string? logStufe = null)
    {
        var einrichtung = await GegebenEineLeereDatenbankAsync(logStufe);
        var festgelegt = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(Beispielpasswort);
        if (festgelegt.Status != 200)
        {
            await einrichtung.DisposeAsync();
            throw new InvalidOperationException($"Die Einrichtung antwortete {festgelegt.Status}: {festgelegt.Inhalt}");
        }

        return einrichtung;
    }

    public async Task<string> WennDieInstanzNachDerEinrichtungGefragtWirdAsync()
    {
        return await _instanz.RufeEinrichtungszustandAsync();
    }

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

    internal Task LegeBestandsbenutzerAnAsync()
    {
        return Benutzeranlage.LegeAnAsync(_datenbank.Verbindungszeichenfolge, "mi", "mi", AnmeldenUndAbmelden.PasswortVonMi);
    }

    public async Task<Apiantwort> WennEinClientRuftAsync(string methode, string pfad, string? cookie = null)
    {
        var anfrage = new Apianfrage(new HttpMethod(methode), pfad, Cookie: cookie);
        return await MerkeAsync(anfrage);
    }

    public async Task<Apiantwort> WennDerSuperadminSeinPasswortFestlegtAsync(string passwort, string? cookie = null, string? herkunft = null)
    {
        var inhalt = JsonSerializer.Serialize(new Dictionary<string, string> { ["passwort"] = passwort });
        var anfrage = new Apianfrage(HttpMethod.Post, Einrichtungspfad, inhalt, "application/json", cookie, herkunft);
        return await MerkeAsync(anfrage);
    }

    public async Task<Apiantwort> WennDieEinrichtungMitInhaltstypGesendetWirdAsync(string? inhaltstyp, string inhalt, bool gestueckelt = false, string? cookie = null)
    {
        var anfrage = new Apianfrage(HttpMethod.Post, Einrichtungspfad, inhalt, inhaltstyp, cookie, Gestueckelt: gestueckelt);
        return await MerkeAsync(anfrage);
    }

    public async Task<Apiantwort> WerBinIchAsync(string? cookie)
    {
        return await WennEinClientRuftAsync("GET", "/api/wer", cookie);
    }

    public static string? SitzungscookieAus(Apiantwort antwort)
    {
        var gesetzt = antwort.GesetzteCookies.FirstOrDefault(zeile => zeile.StartsWith(Sitzungscookie + "=", StringComparison.Ordinal));
        if (gesetzt is null)
        {
            return null;
        }

        return gesetzt.Split(';')[0];
    }

    public static IReadOnlyList<string> CookieattributeAus(Apiantwort antwort)
    {
        var gesetzt = antwort.GesetzteCookies.Single(zeile => zeile.StartsWith(Sitzungscookie + "=", StringComparison.Ordinal));
        return gesetzt.Split(';').Skip(1).Select(teil => teil.Trim().ToLowerInvariant()).ToList();
    }

    public static string FehlercodeAus(Apiantwort antwort)
    {
        try
        {
            using var dokument = JsonDocument.Parse(antwort.Inhalt);
            var hatFehler = dokument.RootElement.TryGetProperty("fehler", out var fehler);
            if (!hatFehler)
            {
                return "";
            }

            return fehler.GetString() ?? "";
        }
        catch (JsonException)
        {
            return "";
        }
    }

    public static string AnmeldenameAus(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("anmeldename").GetString() ?? "";
    }

    public IReadOnlyList<string> RegistrierteApiWege()
    {
        return _instanz.Konsolenprotokoll()
            .Where(zeile => zeile.Ereignis == "api.endpunkt")
            .Select(LiesWegAusProtokollzeile)
            .Distinct()
            .ToList();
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

    public async Task WennDieDatenbankWegbrichtAsync()
    {
        await _datenbank.LoeschenAsync();
    }

    public async Task<int> AnzahlSuperadminsAsync()
    {
        return await Datenbankleser.AnzahlSuperadminsAsync(_datenbank.Verbindungszeichenfolge);
    }

    public async Task<int> AnzahlSitzungenAsync()
    {
        return await Datenbankleser.AnzahlSitzungenAsync(_datenbank.Verbindungszeichenfolge);
    }

    public async Task<string> PasswortHashDesSuperadminsAsync()
    {
        return await Datenbankleser.PasswortHashDesSuperadminsAsync(_datenbank.Verbindungszeichenfolge);
    }

    public async Task<IReadOnlyList<string>> DatenbankspaltenMitAsync(string text)
    {
        return await Datenbankleser.TextspaltenMitAsync(_datenbank.Verbindungszeichenfolge, text);
    }

    public async Task<int> AnzahlTextspaltenAsync()
    {
        return await Datenbankleser.AnzahlTextspaltenAsync(_datenbank.Verbindungszeichenfolge);
    }

    public async Task<Einrichtungsseite> WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite breite)
    {
        return await _instanz.OeffneEinrichtungsseiteAsync(breite);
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

    private static string LiesWegAusProtokollzeile(Protokollzeile zeile)
    {
        return $"{zeile.Text("methode")} {zeile.Text("pfad")}";
    }
}
