using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Abhängigkeiten über die API“ (R00166, I0109, Angriffsmatrix I0109): braucht und verwandt setzen und entfernen, in der Testwelt aus R00042. Die Welt sagt „#1 braucht #2“,
// der Treiber sendet das rohe Request-Target; die Kanten stehen nur in der Datenbank, die Welt zählt sie dort.
internal sealed partial class AufgabeLesen
{
    public const string Braucht = "braucht";
    public const string Verwandt = "verwandt";

    public Task<Apiantwort> WennGesetztWirdAsync(string? cookie, string art, Guid aufgabe, Guid gegenstueck, string? key = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Kantenpfad(art, aufgabe, gegenstueck), Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));

    public Task<Apiantwort> WennEntferntWirdAsync(string? cookie, string art, Guid aufgabe, Guid gegenstueck, string? key = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Kantenpfad(art, aufgabe, gegenstueck), Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));

    public Task<Apiantwort> WennRohKanteGesendetWirdAsync(string? cookie, HttpMethod methode, string pfad, string? inhalt = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(methode, pfad, inhalt, inhalt is null ? null : "application/json", cookie, KoerperbytesLesen: true));

    public async Task<Guid> GegebenDieAufgabeAufEntwicklungInAsync(string titel, string spalte) =>
        await LegeAnAsync(await MiAsync(), titel, AufgabeAnlegen.Board, spalte);

    public async Task WennDieAufgabeInDieSpalteKommtAsync(Guid aufgabe, string spalte)
    {
        var bewegt = await WennBewegtWirdAsync(await MiAsync(), AufgabeAnlegen.Board, aufgabe, await _welt.SpalteAsync(AufgabeAnlegen.Board, spalte));
        Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
    }

    public Task<Sperrhalter> GegebenEinFremdhalterHaeltDieSperreAsync() => Kantenbestand.HaeltDieSperreAsync(Testdatenbank);

    public Task<long> SperrWartendeAsync() => Kantenbestand.SperrWartendeAsync(Testdatenbank);

    public Task<Apiantwort> WennDasBoardGelesenWirdAsync(string cookie) => new BoardApi(_welt.Instanz).LiesAsync(AufgabeAnlegen.Board, cookie);

    public Task<long> KantenAsync() => Kantenbestand.ZaehleAsync(Testdatenbank, "dbo.AufgabeBraucht", "dbo.AufgabeVerwandt");

    public async Task<long> KantenhistorieAsync() =>
        await Kantenbestand.ZaehleWoAsync(Testdatenbank, "dbo.AufgabeEreignis", "Art LIKE 'aufgabe.braucht%' OR Art LIKE 'aufgabe.verwandt%'");

    public async Task GegebenBrauchtAsync(Guid aufgabe, Guid vorgaenger)
    {
        var gesetzt = await WennGesetztWirdAsync(await MiAsync(), Braucht, aufgabe, vorgaenger);
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
    }

    // „Gegeben #4 braucht ein Glied, das nur auf Personal liegt, und das braucht #6“: die Kette #4 → Gehalt-artige Aufgabe → #6 läuft über eine Aufgabe, die mi nicht sieht.
    public async Task GegebenDasGliedUeberPersonalAsync(Guid vorgaenger, Guid nachfolger)
    {
        var glied = await LegeAnAsync(Superadmin, "Geheimes Glied", "personal", "Zu erledigen");
        Assert.That((await WennGesetztWirdAsync(Superadmin, Braucht, nachfolger, glied)).Status, Is.EqualTo(200), "der Superadmin sieht alles");
        Assert.That((await WennGesetztWirdAsync(Superadmin, Braucht, glied, vorgaenger)).Status, Is.EqualTo(200));
    }

    public static JsonElement Abhaengigkeiten(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("abhaengigkeiten").Clone();
    }

    public static string[] Eintraege(JsonElement abhaengigkeiten, string liste) =>
        [.. abhaengigkeiten.GetProperty(liste).EnumerateArray().Select(eintrag =>
            $"{eintrag.GetProperty("aufgabe").GetGuid():D}|{eintrag.GetProperty("titel").GetString()}|{eintrag.GetProperty("wartet").GetBoolean().ToString().ToLowerInvariant()}")];

    public static void DannLiefertDieAntwortNurDenCode(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("Content-Type: application/json").IgnoreCase);
        Assert.That(antwort.Inhalt, Is.EqualTo($$"""{"fehler":"{{fehler}}"}"""), "kein Satz, keine Nummer, kein Titel — die Sätze zeigt das Fenster");
    }

    private static string Kantenpfad(string art, Guid aufgabe, Guid gegenstueck) => $"{Pfadanfang}{aufgabe:D}/{art}/{gegenstueck:D}";
}
