using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Anwendungsregister;

// Die Fachsprache zu R00056: „Gegeben der Remote …“, „Wenn der Superadmin … anlegt“, „Dann liest ein Agent …“. Der Weg ist die API mit
// Cookie (Sitzung) oder Bearer-Schlüssel (Agent); wie die Wege heißen, weiß nur der Treiber.
internal sealed class Remotepflege(BenutzerAnlegen instanz) : IAsyncDisposable
{
    public static readonly Remotezeile Gitnas = new("gitnas", "GitNAS", "ssh://gitnas/srv/git/");
    public static readonly Remotezeile Github = new("github", "GitHub", "git@github.com:organisation/");
    public const string KeinRecht = """{"fehler":"recht.fehlt"}""";
    public const string KeySperre = """{"fehler":"anmeldung.sitzung-erforderlich"}""";
    private readonly RemotesApi _api = new(instanz.Instanz);

    public string Superadmin => instanz.CookieDesSuperadmins;

    internal Testinstanz Instanz => instanz.Instanz;

    internal RemotesApi Api => _api;

    internal ZuordnungenApi Zuordnungen { get; } = new(instanz.Instanz);

    internal AnwendungsregisterApi Anwendungen { get; } = new(instanz.Instanz);

    internal BenutzerAnlegen Welt => instanz;

    public static async Task<Remotepflege> GegebenEingerichteteInstanzAsync() =>
        new(await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync());

    public Task<string> MeldeMiAnAsync() =>
        instanz.MeldeAnUndHoleCookieAsync(BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);

    // Der Agent weist sich mit dem Schlüssel seines Benutzers aus; „Bearer …“ ist der Wert des Kopfes Authorization.
    public Task<string> GegebenEinKeyAsync(string cookie, string name) => HoleKeyAsync(cookie, name);

    public async Task TrageEinAsync(params Remotezeile[] remotes)
    {
        foreach (var remote in remotes)
        {
            var antwort = await _api.LegeAnAsync(Superadmin, remote);
            Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        }
    }

    public async Task LegeAnwendungenAnAsync(params Anwendungszeile[] anwendungen)
    {
        foreach (var anwendung in anwendungen)
        {
            var antwort = await Anwendungen.LegeAnAsync(Superadmin, anwendung);
            Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        }
    }

    public async Task SetzeZuordnungenAsync(string anwendung, params Zuordnungszeile[] liste)
    {
        var antwort = await Zuordnungen.SetzeAsync(Superadmin, anwendung, liste);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public async Task ErwarteRegisterAsync(string? cookie, string? autorisierung, params Remotezeile[] erwartet)
    {
        var antwort = await _api.ListeAsync(cookie, autorisierung);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(RemotesApi.LiesZeilen(antwort), Is.EqualTo(erwartet));
    }

    public async Task ErwarteAbweisungAsync(Apiantwort antwort, int status, string code, string? fall = null)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), $"{fall}: {antwort.Inhalt}");
        Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(code), fall);
        await Task.CompletedTask;
    }

    // Alle Zeilen der Remotes und Zuordnungen als JSON: vorher und nachher Zeichen für Zeichen vergleichbar („Zustand unverändert“).
    public async Task<string> StandAsync() =>
        await Anwendungsbestand.TabelleAsync(instanz.TestdatenbankVerbindung, "GitRemote") +
        await Anwendungsbestand.TabelleAsync(instanz.TestdatenbankVerbindung, "AnwendungRemote");

    // Die Wege (Methode, Pfadvorlage) unter einem Pfadanfang aus der Routentabelle des Programms, nicht aus Beispielen.
    public async Task<(string Methode, string Pfad)[]> LiesWegeUnterAsync(string anfang)
    {
        var wege = await instanz.Instanz.RufeAsync("/api/endpunkte");
        Assert.That(wege.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(wege.Inhalt);
        return dokument.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Select(weg => (Methode: weg.GetProperty("methode").GetString()!, Pfad: weg.GetProperty("pfad").GetString()!))
            .Where(weg => weg.Pfad.StartsWith(anfang, StringComparison.Ordinal)).ToArray();
    }

    public Task<Apiantwort> RufeMitKeyAsync(string methode, string pfad, string key) =>
        instanz.Instanz.SendeAsync(new(new HttpMethod(methode), pfad, Autorisierung: key));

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

    public ValueTask DisposeAsync() => instanz.DisposeAsync();

    private async Task<string> HoleKeyAsync(string cookie, string name)
    {
        var angelegt = await new ApiKeyApi(instanz.Instanz).LegeAnAsync(name, cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + json.RootElement.GetProperty("schluessel").GetString();
    }
}
