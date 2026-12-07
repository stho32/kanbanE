using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class PersonenApi(Testinstanz instanz, string superadmin)
{
    public const string Listenweg = "/api/personen";
    public const string Suchweg = "/api/personen-suche";
    private const string Pfad = Listenweg;
    private const string Json = "application/json";
    private const string Erstpasswort = BenutzerAnlegen.PasswortVonJb;

    public const string EigenesPasswort = "eigenes-passwort-4711";

    // Ein über die Anwendung angelegter Benutzer steht unter der Passwortpflicht (R00039): er meldet sich an und
    // ersetzt das vergebene Passwort, bevor er einen anderen Weg ruft; die Sitzung bleibt gültig.
    public async Task<string> RichteBenutzerEinAsync(string kuerzel)
    {
        var antwort = await LegeBenutzerAnAsync(kuerzel, kuerzel);
        PruefeBenutzerAngelegt(antwort);
        return await new PasswortpflichtApi(instanz).MeldeAnUndErsetzeDasVergebenePasswortAsync(kuerzel, Erstpasswort, EigenesPasswort);
    }

    public Task<Apiantwort> LegeBenutzerAnAsync(string anmeldename, string kuerzel) =>
        LegeBenutzerAnAsync(anmeldename, kuerzel, Erstpasswort);

    public Task<Apiantwort> LegeBenutzerMitPasswortAnAsync(string kuerzel, string passwort) =>
        LegeBenutzerAnAsync(kuerzel, kuerzel, passwort);

    private Task<Apiantwort> LegeBenutzerAnAsync(string anmeldename, string kuerzel, string passwort)
    {
        var inhalt = BenutzerAnlegen.AngabenAlsJson(anmeldename, kuerzel, "Testbenutzer", passwort);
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

    public static Apianfrage Liste(string abfrage, string? cookie, string? autorisierung = null) =>
        new(HttpMethod.Get, Listenweg + abfrage, Cookie: cookie, Accept: Json, Autorisierung: autorisierung);

    public static Apianfrage Suche(string abfrage, string? cookie, string? autorisierung = null) =>
        new(HttpMethod.Get, Suchweg + abfrage, Cookie: cookie, Accept: Json, Autorisierung: autorisierung);

    public static string Fehlercode(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("fehler").GetString() ?? "";
    }

    public static bool Wahrheit(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).GetBoolean();
    }

    public static IReadOnlyList<string> Feldnamen(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
    }

    public static int Zahl(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).GetInt32();
    }

    public static JsonValueKind ArtDesFelds(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).ValueKind;
    }

    public static IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Eintraege(Apiantwort antwort) => Liste(antwort, "eintraege");

    public static IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Treffer(Apiantwort antwort) => Liste(antwort, "treffer");

    private static IReadOnlyList<IReadOnlyDictionary<string, JsonElement>> Liste(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var zeilen = new List<IReadOnlyDictionary<string, JsonElement>>();
        foreach (var element in dokument.RootElement.GetProperty(feld).EnumerateArray())
        {
            zeilen.Add(element.EnumerateObject().ToDictionary(eigenschaft => eigenschaft.Name, eigenschaft => eigenschaft.Value.Clone()));
        }

        return zeilen;
    }
}
