using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class PersonenApi(Testinstanz instanz, string superadmin)
{
    private const string Pfad = "/api/personen";
    private const string Json = "application/json";
    private const string Erstpasswort = BenutzerAnlegen.PasswortVonJb;

    public async Task<string> RichteBenutzerEinAsync(string kuerzel)
    {
        var antwort = await LegeBenutzerAnAsync(kuerzel, kuerzel);
        PruefeBenutzerAngelegt(antwort);
        return await EingerichteteInstanz.MeldeAnAsync(instanz, kuerzel, Erstpasswort);
    }

    public Task<Apiantwort> LegeBenutzerAnAsync(string anmeldename, string kuerzel)
    {
        var inhalt = BenutzerAnlegen.AngabenAlsJson(anmeldename, kuerzel, "Testbenutzer", Erstpasswort);
        return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/benutzer", inhalt, Json, superadmin));
    }

    public Task<Apiantwort> SendeAsync(string inhalt, string? cookie, string typ = Json, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Pfad, inhalt, typ, cookie, Gestueckelt: gestueckelt));

    public async Task PruefeAbweisungVorDemLesenAsync(string cookie)
    {
        var statuszeile = await instanz.SendeNurKopfAsync(Pfad, cookie, 16385);
        Assert.That(statuszeile, Does.StartWith("HTTP/1.1 413 "));
    }

    public async Task PruefeArtIstNichtAenderbarAsync(string cookie)
    {
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, Pfad + "/entw", """{"art":"human"}""", Json, cookie));
        Assert.That(antwort.Status, Is.EqualTo(404), antwort.Inhalt);
    }

    public async Task PruefeAnmeldungAbgewiesenAsync(string kuerzel)
    {
        var inhalt = JsonSerializer.Serialize(new { anmeldename = kuerzel, passwort = Erstpasswort });
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", inhalt, Json));
        Assert.That(antwort.Status, Is.EqualTo(401), antwort.Inhalt);
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }

    public static void PruefeAngelegt(Apiantwort antwort, string kuerzel, string name, string art)
    {
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(BenutzerAnlegen.FeldnamenAus(antwort), Is.EquivalentTo(new[] { "kuerzel", "name", "art" }));
        Assert.That(BenutzerAnlegen.TextfeldAus(antwort, "kuerzel"), Is.EqualTo(kuerzel));
        Assert.That(BenutzerAnlegen.TextfeldAus(antwort, "name"), Is.EqualTo(name));
        Assert.That(BenutzerAnlegen.TextfeldAus(antwort, "art"), Is.EqualTo(art));
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"));
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("location:"));
    }

    public static void PruefeBenutzerAngelegt(Apiantwort antwort) => Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);

    public static void PruefeFormfehler(Apiantwort antwort, string code) => PruefeAbgewiesen(antwort, 400, code);

    public static void PruefeKonflikt(Apiantwort antwort, string code) => PruefeAbgewiesen(antwort, 409, code);

    public static void PruefeSitzungFehlt(Apiantwort antwort) => PruefeAbgewiesen(antwort, 401, "anmeldung.erforderlich");

    public static void PruefeKeinJson(Apiantwort antwort) => PruefeAbgewiesen(antwort, 415, "anfrage.kein-json");

    public static void PruefeZuGross(Apiantwort antwort) => PruefeAbgewiesen(antwort, 413, "anfrage.zu-gross");

    private static void PruefeAbgewiesen(Apiantwort antwort, int status, string code)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(code));
    }
}
