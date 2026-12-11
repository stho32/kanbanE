using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die vier Wege der Spalten (R00117, ADR-0078): nur Methoden und Adressen, kein Urteil. Die Id steht als Text, damit die Formproben jede Schreibweise senden können.
internal sealed class SpaltenApi(Testinstanz instanz)
{
    public const string Json = "application/json";

    public Task<Apiantwort> LegeAnAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Sammlung(slug), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> BenenneUmAsync(string slug, string id, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Einzeln(slug, id) + "/name", rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung));

    public Task<Apiantwort> OrdneAsync(string slug, string id, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Einzeln(slug, id) + "/stelle", rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung));

    public Task<Apiantwort> EntferneAsync(string slug, string id, string? cookie, string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Einzeln(slug, id), Cookie: cookie, Herkunft: herkunft, Autorisierung: autorisierung));

    // Die Spalten des Boards in Reihenfolge: Id, Name, Abschlussspalte, Zahl der Karten (aus dem Lesen des Boards).
    public async Task<IReadOnlyList<Spaltenzeile>> LiesAsync(string slug, string cookie)
    {
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{slug}", Cookie: cookie));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return [.. dokument.RootElement.GetProperty("spalten").EnumerateArray().Select(spalte => new Spaltenzeile(
            spalte.GetProperty("id").GetInt32(), spalte.GetProperty("name").GetString()!, spalte.GetProperty("abschluss").GetBoolean(),
            spalte.GetProperty("anzahl").GetInt32()))];
    }

    public static void PruefeFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })));
    }

    private static string Sammlung(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/spalten";

    private static string Einzeln(string slug, string id) => $"{Sammlung(slug)}/{id}";

    internal sealed record Spaltenzeile(int Id, string Name, bool Abschluss, int Karten);
}
