using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Wege der Berichtsbasis eines Boards (R00130, ADR-0085): nur Methoden und Adressen, kein Urteil. Der Körper steht als Text, damit die Formproben jede Schreibweise senden können.
internal sealed class BerichtsbasisApi(Testinstanz instanz)
{
    public const string Json = "application/json";

    public Task<Apiantwort> SetzeRechnenAbAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Pfad(slug, "rechnen-ab"), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> SetzeErledigtHeisstAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Pfad(slug, "erledigt-heisst"), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> LiesAsync(string slug, string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Pfad(slug, "berichtsbasis"), Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> SendeMitMethodeAsync(HttpMethod methode, string slug, string weg, string? cookie) =>
        instanz.SendeAsync(new Apianfrage(methode, Pfad(slug, weg), methode == HttpMethod.Delete ? null : "{}", Json, cookie));

    public static Berichtsbasisstand LiesStand(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var wurzel = dokument.RootElement;
        Assert.That(wurzel.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "rechnenAb", "erledigtHeisst" }), "genau diese zwei Felder");
        var erledigt = wurzel.GetProperty("erledigtHeisst");
        Assert.That(erledigt.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "spalteId", "name", "gesetzt" }));
        string? rechnenAb = null;
        if (wurzel.GetProperty("rechnenAb").ValueKind == JsonValueKind.String)
        {
            rechnenAb = wurzel.GetProperty("rechnenAb").GetString();
        }

        return new Berichtsbasisstand(rechnenAb, erledigt.GetProperty("spalteId").GetInt32(), erledigt.GetProperty("name").GetString()!, erledigt.GetProperty("gesetzt").GetBoolean());
    }

    public static void PruefeFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })));
    }

    private static string Pfad(string slug, string weg) => $"/api/boards/{Uri.EscapeDataString(slug)}/{weg}";

    internal sealed record Berichtsbasisstand(string? RechnenAb, int SpalteId, string Name, bool Gesetzt);
}
