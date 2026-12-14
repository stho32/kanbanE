using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Vorlieben;

// Fachsprache der Interaction I0163 „Thema je Benutzer“ (R00099, Angriffsmatrix I0163): zwei Benutzer, mehrere Sitzungen und Keys;
// alle Pfade, Köpfe und Statuscodes stehen nur in den Treibern.
internal sealed class ThemaJeBenutzer : IAsyncDisposable
{
    public const string Pfad = "/api/wer/vorlieben";
    public const string Json = "application/json";
    public const string Anfangsthema = "hell";

    private readonly AnmeldenUndAbmelden _instanz;

    private ThemaJeBenutzer(AnmeldenUndAbmelden instanz, string mi, string miZweite, string jb, string keyMi, string keyJb)
    {
        _instanz = instanz;
        Mi = mi;
        MiZweite = miZweite;
        Jb = jb;
        KeyMi = keyMi;
        KeyJb = keyJb;
    }

    public AnmeldenUndAbmelden Instanz => _instanz;

    public string Mi { get; }

    public string MiZweite { get; }

    public string Jb { get; }

    public string Superadmin => _instanz.CookieDesSuperadmins;

    public string KeyMi { get; }

    public string KeyJb { get; }

    public string Herkunft => _instanz.EigeneHerkunft;

    public string Verbindung => _instanz.TestdatenbankVerbindung;

    // mi ohne Wahl, jb mit „hell“ (zuvor gesetzt): „Zustand unverändert“ heißt beide Themen und die Zeilenzahl.
    public static async Task<ThemaJeBenutzer> GegebenMiUndJbAsync(string? logStufe = null)
    {
        var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync(logStufe);
        try
        {
            var passwort = new EigenesPasswort(instanz);
            var jb = await passwort.JbIstAngemeldetAsync();
            var mi = await instanz.GegebenMiIstAngemeldetAsync();
            var miZweite = await instanz.GegebenMiIstAngemeldetAsync();
            var keyMi = await LegeKeyAnAsync(instanz, mi);
            var keyJb = await LegeKeyAnAsync(instanz, jb);
            var welt = new ThemaJeBenutzer(instanz, mi, miZweite, jb, keyMi, keyJb);
            var gesetzt = await welt.SetzeAsync(jb, Anfangsthema);
            Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
            return welt;
        }
        catch
        {
            await instanz.DisposeAsync();
            throw;
        }
    }

    private static async Task<string> LegeKeyAnAsync(AnmeldenUndAbmelden instanz, string cookie)
    {
        var angelegt = await new ApiKeyApi(instanz.Instanz).LegeAnAsync("thema", cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var dokument = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + dokument.RootElement.GetProperty("schluessel").GetString();
    }

    public static string Koerper(string wort) => JsonSerializer.Serialize(new { thema = wort });

    public Task<Apiantwort> SetzeAsync(string? cookie, string wort) => PatchAsync(cookie, Koerper(wort));

    // Das Schreiben mit eigener Herkunft ist der Normalfall des Browsers; wer sie weglassen will, übergibt `herkunft: null` ausdrücklich.
    public Task<Apiantwort> PatchAsync(string? cookie, string? inhalt, string? typ = Json, string? bearer = null, string? herkunft = "eigene",
        bool gestueckelt = false, string pfad = Pfad, string methode = "PATCH", string? abrufStelle = null,
        IReadOnlyList<KeyValuePair<string, string>>? koepfe = null, byte[]? bytes = null)
    {
        var ursprung = herkunft;
        if (herkunft == "eigene")
        {
            ursprung = Herkunft;
        }

        return _instanz.SendeUndMerkeAsync(new Apianfrage(new HttpMethod(methode), pfad, inhalt, typ, cookie, ursprung, abrufStelle, gestueckelt, bearer,
            Zusatzkoepfe: koepfe, Inhaltsbytes: bytes));
    }

    public Task<Rohantwort> RohAsync(string methode, string ziel, IReadOnlyList<string> kopfzeilen, string? rumpf = null) =>
        _instanz.Instanz.SendeRohMitMethodeAsync(methode, ziel, kopfzeilen, rumpf);

    public string[] RohkoepfeFuer(string cookie, params string[] weitere) =>
        [$"Cookie: {cookie}", $"Origin: {Herkunft}", $"Content-Type: {Json}", .. weitere];

    public Task<Apiantwort> WerAsync(string? cookie, string? bearer = null, string zusatz = "") =>
        _instanz.SendeUndMerkeAsync(new Apianfrage(HttpMethod.Get, "/api/wer" + zusatz, Cookie: cookie, Autorisierung: bearer));

    public async Task<string?> ThemaAsync(string? cookie, string? bearer = null)
    {
        var antwort = await WerAsync(cookie, bearer);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("vorlieben").GetProperty("thema").GetString();
    }

    public async Task<string?> ThemaInDerDatenbankAsync(string anmeldename)
    {
        var zeilen = await Datenbankleser.LiesTexteAsync(Verbindung, $"""
            SELECT v.Thema
              FROM dbo.Benutzervorliebe v
              JOIN dbo.Benutzer         b ON b.Id = v.BenutzerId
             WHERE b.Anmeldename = N'{anmeldename}';
            """);
        return zeilen.SingleOrDefault();
    }

    // Die Kennung von jb in der Datenbank: eine Kennung im Pfad, in der Abfrage oder im Körper meint immer ihn, nie mi.
    public Task<int> JbIdAsync() => Datenbankleser.LiesIntAsync(Verbindung, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'jb';");

    public Task<int> ZeilenAsync() => Datenbankleser.LiesIntAsync(Verbindung, "SELECT COUNT(*) FROM dbo.Benutzervorliebe;");

    // „Zustand unverändert“ (Angriffsmatrix, Kopf): Zeilenzahl und beide Themen in der Datenbank.
    public async Task<string> ZustandAsync() =>
        $"{await ZeilenAsync()}|mi={await ThemaInDerDatenbankAsync("mi")}|jb={await ThemaInDerDatenbankAsync("jb")}";

    public async Task BleibtUnveraendertAsync(Func<Task> aktion, string grund)
    {
        var vorher = await ZustandAsync();
        await aktion();
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), grund);
    }

    public ValueTask DisposeAsync() => _instanz.DisposeAsync();

    public static void IstFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{fehler}\"}}"));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }

    public static void IstSatz(Apiantwort antwort, string wort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"thema\":\"{wort}\",\"tastenkuerzel\":true}}"));
    }

    // Der Körper „genau 16 384 Byte“: gültiges JSON, mit Leerraum aufgefüllt.
    public static string KoerperMitLaenge(int bytes, string wort = "hell")
    {
        var kern = Koerper(wort);
        return kern + new string(' ', bytes - kern.Length);
    }
}
