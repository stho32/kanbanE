using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Treiber.AnwendungsregisterApi;

namespace KanbanE.AcceptanceTests.Testsprache.Anwendungsregister;

internal sealed class Registerpflege(BenutzerAnlegen instanz) : IAsyncDisposable
{
    public static readonly Anwendungszeile KanbanD = new("kd", "kanbanD", "ssh://host/kanbanD");
    public static readonly Anwendungszeile Gitreview = new("gw", "gitreviewA", null);
    private readonly AnwendungsregisterApi _api = new(instanz.Instanz);
    private string Superadmin => instanz.CookieDesSuperadmins;

    public static async Task<Registerpflege> GegebenEingerichteteInstanzAsync() =>
        new(await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync());

    public Task<string> MeldeMiAnAsync() =>
        instanz.MeldeAnUndHoleCookieAsync(BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);

    public async Task TrageEinAsync(Anwendungszeile anwendung) =>
        ErwarteGespeichert(await _api.LegeAnAsync(Superadmin, anwendung), 201, anwendung);

    public async Task AendereAsync(Anwendungszeile anwendung) =>
        ErwarteGespeichert(await _api.AendereAsync(Superadmin, anwendung), 200, anwendung);

    public async Task EntferneAsync(string kuerzel) =>
        Assert.That((await _api.EntferneAsync(Superadmin, kuerzel)).Status, Is.EqualTo(204));

    public Task ErwarteRegisterAsync(params Anwendungszeile[] erwartet) => ErwarteRegisterMitSitzungAsync(Superadmin, erwartet);

    public Task ErwarteRegisterVonMiAsync(string cookie, params Anwendungszeile[] erwartet) =>
        ErwarteRegisterMitSitzungAsync(cookie, erwartet);

    private async Task ErwarteRegisterMitSitzungAsync(string cookie, Anwendungszeile[] erwartet) =>
        Assert.That(await _api.LiesAsync(cookie), Is.EqualTo(erwartet));

    public async Task ErwarteUnbekanntBeimEntfernenAsync(string kuerzel) =>
        ErwarteAbweisung(await _api.EntferneAsync(Superadmin, kuerzel), 404, "anwendung.unbekannt");

    public async Task ErwarteEintragsfehlerAsync(Anwendungszeile anwendung, string code) =>
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, anwendung), 400, code);

    public async Task ErwarteLesesperreOhneSitzungAsync() =>
        ErwarteAbweisung(await _api.ListeAsync(null), 401, "anmeldung.erforderlich");

    public Task PruefeLesevertragAsync() => _api.PruefeVertragAsync(Superadmin);

    public async Task ErwartePflegeverboteAsync(string mi, Anwendungszeile vorhanden)
    {
        ErwarteAbweisung(await _api.LegeAnAsync(mi, Gitreview), 403, "recht.fehlt");
        ErwarteAbweisung(await _api.AendereAsync(mi, vorhanden with { Name = "Nicht erlaubt" }), 403, "recht.fehlt");
        ErwarteAbweisung(await _api.EntferneAsync(mi, vorhanden.Kuerzel), 403, "recht.fehlt");
        await ErwarteRegisterVonMiAsync(mi, vorhanden);
    }

    public async Task ErwarteKonflikteAsync(Anwendungszeile vorhanden)
    {
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, vorhanden with { Name = "Anderer Name" }),
            409, "anwendung.kuerzel-vergeben");
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, vorhanden with { Kuerzel = "kd2", Name = vorhanden.Name.ToUpperInvariant() }),
            409, "anwendung.name-vergeben");
    }

    public async Task ErwarteGenauEineAnlageBeiGleichzeitigkeitAsync(Anwendungszeile anwendung)
    {
        var antworten = await Task.WhenAll(_api.LegeAnAsync(Superadmin, anwendung), _api.LegeAnAsync(Superadmin, anwendung));
        Assert.That(antworten.Select(antwort => antwort.Status), Is.EquivalentTo(new[] { 201, 409 }));
        ErwarteGespeichert(antworten.Single(antwort => antwort.Status == 201), 201, anwendung);
        ErwarteAbweisung(antworten.Single(antwort => antwort.Status == 409), 409, "anwendung.kuerzel-vergeben");
        await ErwarteRegisterAsync(anwendung);
    }

    public async Task ErwarteVollesRegisterAsync(Anwendungszeile anwendung) =>
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, anwendung), 409, "anwendung.zu-viele");

    public async Task ErwarteKoerpergrenzenAsync(string kuerzel)
    {
        foreach (var pfadkuerzel in new[] { null, kuerzel })
        {
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, new string('x', 16385)), 413, "anfrage.zu-gross");
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, new string('x', 1024 * 1024), gestueckelt: true),
                413, "anfrage.zu-gross");
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, "{}", "text/plain"), 415, "anfrage.kein-json");
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, """{"name":"Neu","fremd":true}"""), 400, "anfrage.ungueltig");
        }

        ErwarteAbweisung(await _api.SendeAsync(Superadmin, kuerzel, """{"kuerzel":"neu","name":"Neu"}"""), 400, "anfrage.ungueltig");
    }

    public async Task PruefeProtokollAsync(Anwendungszeile markierteAnwendung)
    {
        foreach (var ereignis in new[] { "anwendung.angelegt", "anwendung.geaendert", "anwendung.entfernt" })
        {
            var protokolliert = await instanz.ProtokollEnthaeltBinnenSekundenAsync(
                zeile => zeile.Ereignis == ereignis && zeile.Text("kuerzel") == markierteAnwendung.Kuerzel, 10);
            Assert.That(protokolliert, Is.True, ereignis);
        }

        var kontrollmarke = new Anwendungszeile("logprobe", "Protokollkontrolle", null);
        await TrageEinAsync(kontrollmarke);
        var kontrolliert = await instanz.ProtokollEnthaeltBinnenSekundenAsync(
            zeile => zeile.Ereignis == "anwendung.angelegt" && zeile.Text("kuerzel") == kontrollmarke.Kuerzel, 10);
        Assert.That(kontrolliert, Is.True);
        var protokoll = instanz.Konsolenausgabe();
        Assert.That(protokoll, Has.Some.Contains(kontrollmarke.Kuerzel));
        Assert.That(protokoll, Has.None.Contains(markierteAnwendung.Name));
        Assert.That(protokoll, Has.None.Contains(markierteAnwendung.Repository!));
        var abweisungen = instanz.Instanz.Konsolenprotokoll()
            .Where(zeile => zeile.Ereignis == "anwendung.abgewiesen" && zeile.Text("grund") == "recht.fehlt");
        Assert.That(abweisungen.Count(), Is.EqualTo(3));
    }

    public async Task PruefeRepositorytextOhneVerbindungAsync(bool auchImBrowser = false)
    {
        using var socket = new Repositorysocket();
        var kd = KanbanD with { Repository = $"ssh://127.0.0.1:{socket.Port}/kanbanD" };
        var gw = Gitreview with { Repository = $"http://127.0.0.1:{socket.Port}/gitreviewA" };
        await TrageEinAsync(kd);
        await TrageEinAsync(gw);
        var geaendert = kd with { Repository = $"git@127.0.0.1:{socket.Port}" };
        await AendereAsync(geaendert);
        await ErwarteRegisterAsync(gw, geaendert);
        if (auchImBrowser)
        {
            await using var browser = await MeldeImBrowserAnAsync(false, 1024);
            await browser.Anwendungen.OeffneUeberKontoAsync();
            await browser.Anwendungen.PruefeReinenTextAsync(gw);
            await browser.Anwendungen.PruefeReinenTextAsync(geaendert);
            await socket.PruefeNurDieKontrollverbindungAsync();
            return;
        }

        await socket.PruefeNurDieKontrollverbindungAsync();
    }

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(bool dunkel, int breite)
    {
        var seite = await instanz.Instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
        try
        {
            await seite.Klassen.StellBreiteEinAsync(breite);
            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    private static void ErwarteAbweisung(Apiantwort antwort, int status, string code)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(code));
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await instanz.Instanz.BeendeGeordnetAsync();
        }
        finally
        {
            await instanz.DisposeAsync();
        }
    }
}
