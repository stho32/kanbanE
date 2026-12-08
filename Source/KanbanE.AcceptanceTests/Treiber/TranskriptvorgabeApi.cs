using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Treiber der Wege der Vorgabe „Transkripte erfassen“ (R00098): Pfade, Methoden und JSON-Felder stehen nur hier, nie in den Testfällen.
internal sealed class TranskriptvorgabeApi(Testinstanz instanz)
{
    public const string Pfad = "/api/transkripte/vorgabe";
    public const string Boardpfad = "/api/boards/{slug}/transkripte";
    private const string Json = "application/json";

    public Task<Apiantwort> LiesAsync(string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Get, Pfad, Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> SetzeAsync(string? cookie, bool erfassen, string? autorisierung = null, string? herkunft = null, string? abrufStelle = null) =>
        SendeAsync(cookie, JsonSerializer.Serialize(new { erfassen }), autorisierung: autorisierung, herkunft: herkunft, abrufStelle: abrufStelle);

    // Für Körper, die der Treiber nicht selbst bildet: Text statt Wahrheitswert, fehlende oder doppelte Felder, Größe, Typ.
    public Task<Apiantwort> SendeAsync(string? cookie, string inhalt, string typ = Json, bool gestueckelt = false, string? autorisierung = null,
        string? herkunft = null, string? abrufStelle = null) =>
        instanz.SendeAsync(new(HttpMethod.Put, Pfad, inhalt, typ, cookie, herkunft, abrufStelle, gestueckelt, autorisierung));

    public Task<Apiantwort> LiesBoardAsync(string slug, string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Get, BoardwegVon(slug), Cookie: cookie, Autorisierung: autorisierung));

    public static string BoardwegVon(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/transkripte";

    public static Vorgabestand LiesStand(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var wurzel = dokument.RootElement;
        return new Vorgabestand(wurzel.GetProperty("erfassen").GetBoolean(), TextOderNull(wurzel, "gesetztAm"), TextOderNull(wurzel, "gesetztVon"));
    }

    public static Boardwert LiesBoardwert(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return new Boardwert(dokument.RootElement.GetProperty("erfassen").GetBoolean(), dokument.RootElement.GetProperty("quelle").GetString()!);
    }

    private static string? TextOderNull(JsonElement wurzel, string feld)
    {
        var wert = wurzel.GetProperty(feld);
        if (wert.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return wert.GetString();
    }
}

internal sealed record Vorgabestand(bool Erfassen, string? GesetztAm, string? GesetztVon);

internal sealed record Boardwert(bool Erfassen, string Quelle);
