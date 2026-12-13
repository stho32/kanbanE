using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Wege „Transkripte erfassen“ eines Boards (R00135, ADR-0087): nur Methoden und Adressen, kein Urteil. Der Körper steht als Text, damit die Formproben jede Schreibweise senden können;
// Methode, Pfad, Köpfe und Statuscodes stehen nur hier, nie in den Testfällen.
internal sealed class BoardTranskripteApi(Testinstanz instanz)
{
    public const string Json = "application/json";

    public Task<Apiantwort> WaehleAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false, string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Pfad(slug), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> WaehleAsync(string slug, string? cookie, bool erfassen) => WaehleAsync(slug, cookie, erfassen ? """{"erfassen":true}""" : """{"erfassen":false}""");

    // „Zurück auf die Vorgabe“; ein Körper ist nur für die Probe „wird nie gelesen“ da.
    public Task<Apiantwort> SetzeZurueckAsync(string slug, string? cookie, string? rumpf = null, string? inhaltstyp = null, bool gestueckelt = false, string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Pfad(slug), rumpf, inhaltstyp ?? (rumpf is null ? null : Json), cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> LiesAsync(string slug, string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Pfad(slug), Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> SendeMitMethodeAsync(HttpMethod methode, string slug, string? cookie, string? rumpf = null, string? abfrage = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        instanz.SendeAsync(new Apianfrage(methode, Pfad(slug) + abfrage, rumpf, rumpf is null ? null : Json, cookie, Zusatzkoepfe: zusatzkoepfe));

    public Task<Apiantwort> SendeRohenPfadAsync(HttpMethod methode, string pfad, string? cookie, string? rumpf = null) =>
        instanz.SendeAsync(new Apianfrage(methode, pfad, rumpf, rumpf is null ? null : Json, cookie));

    // Der Stand als „erfassen/quelle/vorgabe“ mit den Wörtern an und aus; prüft nebenbei Status 200, genau diese drei Felder und `Cache-Control: no-store`.
    public static string LiesStand(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var wurzel = dokument.RootElement;
        Assert.That(wurzel.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "erfassen", "quelle", "vorgabe" }), "genau diese Felder, nichts über Handelnde oder Zeiten");
        Assert.That(antwort.Kopfzeilen, Has.Some.Matches<string>(zeile => zeile.StartsWith("cache-control:", StringComparison.OrdinalIgnoreCase) && zeile.Contains("no-store")), "Cache-Control: no-store");
        var quelle = wurzel.GetProperty("quelle").GetString();
        Assert.That(quelle, Is.AnyOf("board", "vorgabe"));
        return $"{Wort(wurzel.GetProperty("erfassen").GetBoolean())}/{quelle}/{Wort(wurzel.GetProperty("vorgabe").GetBoolean())}";
    }

    public static void PruefeFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })));
    }

    public static string Pfad(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/transkripte";

    private static string Wort(bool erfassen) => erfassen ? "an" : "aus";
}
