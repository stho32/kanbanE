using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Wege der Fever-Einstellungen eines Boards (R00131, ADR-0086): nur Methoden und Adressen, kein Urteil. Der Körper steht als Text, damit die Formproben jede Schreibweise senden können.
internal sealed class FeverApi(Testinstanz instanz)
{
    public const string Json = "application/json";
    private static readonly HttpMethod Patch = new("PATCH");

    public Task<Apiantwort> SetzeAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false, string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(Patch, Pfad(slug), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> LiesAsync(string slug, string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Pfad(slug), Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> SendeMitMethodeAsync(HttpMethod methode, string slug, string? cookie, string? rumpf = null) =>
        instanz.SendeAsync(new Apianfrage(methode, Pfad(slug), rumpf, rumpf is null ? null : Json, cookie));

    // Der Stand der Antwort als Text „puffer|perzentil|wochentage|gelbVon-gelbBis|rotVon-rotBis|aufloesung|zieltermin|vorgabe,…“ (leer als -); prüft nebenbei, dass genau diese Felder da sind.
    public static string LiesStand(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var wurzel = dokument.RootElement;
        Assert.That(wurzel.EnumerateObject().Select(feld => feld.Name),
            Is.EquivalentTo(new[] { "puffer", "perzentil", "wochentage", "gelb", "rot", "aufloesung", "zieltermin", "vorgabe" }), "genau diese Felder, nichts über Handelnde oder Zeiten");
        foreach (var zone in new[] { "gelb", "rot" })
        {
            Assert.That(wurzel.GetProperty(zone).EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "von", "bis" }));
        }

        return string.Join('|', Zahl(wurzel, "puffer"), Zahl(wurzel, "perzentil"), Zahl(wurzel, "wochentage"), Zone(wurzel, "gelb"), Zone(wurzel, "rot"),
            Text(wurzel, "aufloesung"), Text(wurzel, "zieltermin"), string.Join(',', wurzel.GetProperty("vorgabe").EnumerateArray().Select(wert => wert.GetString())));
    }

    public static void PruefeFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })));
    }

    private static string Zahl(JsonElement wurzel, string name) => wurzel.GetProperty(name).ValueKind == JsonValueKind.Null ? "-" : wurzel.GetProperty(name).GetInt32().ToString();

    private static string Text(JsonElement wurzel, string name) => wurzel.GetProperty(name).ValueKind == JsonValueKind.Null ? "-" : wurzel.GetProperty(name).GetString()!;

    private static string Zone(JsonElement wurzel, string name) => $"{wurzel.GetProperty(name).GetProperty("von").GetInt32()}-{wurzel.GetProperty(name).GetProperty("bis").GetInt32()}";

    private static string Pfad(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/fever";
}
