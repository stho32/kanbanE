using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Wege der Klassen eines Boards (R00123, ADR-0082): nur Methoden und Adressen, kein Urteil. Der Schlüssel steht als Text, damit die Formproben jede Schreibweise senden können.
internal sealed class BoardklassenApi(Testinstanz instanz)
{
    public const string Json = "application/json";

    public Task<Apiantwort> SetzeQuelleAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Quelle(slug), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> LegeAnAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Sammlung(slug), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> AendereAsync(string slug, string schluessel, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false,
        string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Einzeln(slug, schluessel), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> EntferneAsync(string slug, string schluessel, string? cookie, string? autorisierung = null, string? herkunft = null, string abfrage = "") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Einzeln(slug, schluessel) + abfrage, Cookie: cookie, Herkunft: herkunft, Autorisierung: autorisierung));

    // Die Klassen und die Quelle des Boards aus dem Lesen des Boards.
    public async Task<Boardklassen> LiesAsync(string slug, string cookie)
    {
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{slug}", Cookie: cookie));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return new Boardklassen(dokument.RootElement.GetProperty("klassenquelle").GetString()!, KlassenApi.LiesZeilen(antwort));
    }

    public static Boardklassen LiesAntwort(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return new Boardklassen(dokument.RootElement.GetProperty("quelle").GetString()!, KlassenApi.LiesZeilen(antwort));
    }

    public static void PruefeFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })));
    }

    private static string Sammlung(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/klassen";

    private static string Einzeln(string slug, string schluessel) => $"{Sammlung(slug)}/{schluessel}";

    private static string Quelle(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/klassenquelle";

    internal sealed record Boardklassen(string Quelle, Klassenzeile[] Klassen);
}
