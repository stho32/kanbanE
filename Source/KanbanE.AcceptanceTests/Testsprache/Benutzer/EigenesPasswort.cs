using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.BL.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal sealed class EigenesPasswort(AnmeldenUndAbmelden instanz)
{
    public const string Alt = AnmeldenUndAbmelden.PasswortVonMi;
    public const string Neu = "mi-neues-passwort-2026";
    public const string Vertippt = "mi-passwort-0816";

    public Task<string> MiIstAngemeldetAsync() => instanz.GegebenMiIstAngemeldetAsync();

    public const string PasswortVonJb = "jb-passwort-4711";

    public Task<string> JbIstAngemeldetAsync() => BenutzerIstAngemeldetAsync("jb", PasswortVonJb);

    public async Task<string> BenutzerIstAngemeldetAsync(string name, string passwort, string? kuerzel = null)
    {
        await instanz.LegeBenutzerAnAsync(name, passwort, kuerzel);
        var anmeldung = await instanz.WennSichEinClientAnmeldetAsync(name, passwort);
        Assert.That(anmeldung.Status, Is.EqualTo(200));
        return SuperadminFestlegen.SitzungscookieAus(anmeldung)!;
    }

    public async Task GegebenFehlversucheBeimAendernAsync(string sitzung, int anzahl)
    {
        for (var versuch = 1; versuch <= anzahl; versuch++)
        {
            IstFehler(await AendereAsync(sitzung, Vertippt), 400, "passwort.bisheriges-falsch");
        }
    }

    public async Task GegebenFehlversucheBeimAnmeldenAsync(int anzahl)
    {
        for (var versuch = 1; versuch <= anzahl; versuch++)
        {
            IstFehler(await instanz.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, Vertippt), 401, "anmeldung.fehlgeschlagen");
        }
    }

    public Task<string> PasswortHashVonAsync(string anmeldename) => Benutzerbestand.PasswortHashAsync(instanz.TestdatenbankVerbindung, anmeldename);

    public static void IstGesperrt(Apiantwort antwort, string grund)
    {
        var sekunden = FehlversucheBremsen.WartezeitAus(antwort);
        Assert.That(antwort.Status, Is.EqualTo(429), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{grund}\",\"wartezeitSekunden\":{sekunden}}}"));
        Assert.That(sekunden, Is.InRange(1, 30));
        Assert.That(antwort.Kopfzeilen, Does.Contain($"retry-after: {sekunden}").And.Contain("cache-control: no-store"));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }

    public Anmeldeschleifen StarteAnmeldeschleifenMitAltemPasswort(int anzahl) => new(instanz, Alt, anzahl);

    public Task<Apiantwort> AendereAsync(string? sitzung, string bisheriges = Alt, string neues = Neu,
        string? herkunft = null, string? abrufStelle = null) =>
        instanz.SendeUndMerkeAsync(PasswortaenderungApi.Aenderung(sitzung, bisheriges, neues, herkunft, abrufStelle));

    public Task<Apiantwort> SendeKoerperAsync(string sitzung, string inhalt, string typ, bool gestueckelt) =>
        instanz.SendeUndMerkeAsync(PasswortaenderungApi.MitKoerper(sitzung, inhalt, typ, gestueckelt));

    public async Task SitzungGehoertAsync(string sitzung, string name)
    {
        var wer = await instanz.WerBinIchAsync(sitzung);
        Assert.That(wer.Status, Is.EqualTo(200));
        Assert.That(SuperadminFestlegen.AnmeldenameAus(wer), Is.EqualTo(name));
    }

    public async Task SitzungIstBeendetAsync(string sitzung) =>
        IstFehler(await instanz.WerBinIchAsync(sitzung), 401, "anmeldung.erforderlich");

    public async Task NurDiesesPasswortGiltAsync(string gueltig, string ungueltig)
    {
        var abgewiesen = await instanz.WennSichEinClientAnmeldetAsync("mi", ungueltig);
        IstFehler(abgewiesen, 401, "anmeldung.fehlgeschlagen");
        var angemeldet = await instanz.WennSichEinClientAnmeldetAsync("mi", gueltig);
        Assert.That(angemeldet.Status, Is.EqualTo(200));
    }

    // Ohne Anmeldung gefragt: Wer das alte Passwort in Schleifen versucht, löst die Bremse aus, und eine Anmeldung wäre dann 429.
    public async Task NurDiesesPasswortGiltImBestandAsync(string gueltig, string ungueltig)
    {
        var abgelegt = new Passworthash(await PasswortHashVonAsync("mi"));
        var passwort = new Passwort(new Zufall());
        Assert.That(passwort.Stimmt(abgelegt, gueltig), Is.True, "der abgelegte Hash gehört zum neuen Passwort");
        Assert.That(passwort.Stimmt(abgelegt, ungueltig), Is.False, "der abgelegte Hash gehört nicht mehr zum alten Passwort");
    }

    public static void IstFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status));
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{fehler}\"}}"));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }
}

internal sealed class Anmeldeschleifen
{
    private readonly System.Collections.Concurrent.ConcurrentBag<string> _sitzungen = [];
    private readonly Task[] _schleifen;
    private volatile bool _angehalten;

    public Anmeldeschleifen(AnmeldenUndAbmelden instanz, string passwort, int anzahl)
    {
        _schleifen = Enumerable.Range(0, anzahl).Select(_ => Task.Run(() => MeldeSichAnAsync(instanz, passwort))).ToArray();
    }

    public IReadOnlyCollection<string> Sitzungen => _sitzungen.ToArray();

    public async Task HalteAnAsync()
    {
        _angehalten = true;
        await Task.WhenAll(_schleifen);
    }

    private async Task MeldeSichAnAsync(AnmeldenUndAbmelden instanz, string passwort)
    {
        while (!_angehalten)
        {
            var antwort = await instanz.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, passwort);
            var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
            if (antwort.Status == 200 && cookie is not null)
            {
                _sitzungen.Add(cookie);
            }
        }
    }
}
