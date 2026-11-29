using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal sealed class EigenesPasswort(AnmeldenUndAbmelden instanz)
{
    public const string Alt = AnmeldenUndAbmelden.PasswortVonMi;
    public const string Neu = "mi-neues-passwort-2026";
    public const string Vertippt = "mi-passwort-0816";

    public Task<string> MiIstAngemeldetAsync() => instanz.GegebenMiIstAngemeldetAsync();

    public async Task<string> JbIstAngemeldetAsync()
    {
        const string passwort = "jb-passwort-4711";
        await instanz.LegeBenutzerAnAsync("jb", passwort);
        var anmeldung = await instanz.WennSichEinClientAnmeldetAsync("jb", passwort);
        Assert.That(anmeldung.Status, Is.EqualTo(200));
        return SuperadminFestlegen.SitzungscookieAus(anmeldung)!;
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
