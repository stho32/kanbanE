using System.Text.Json;

namespace KanbanE.Web.Api;

// Wirkung, Mindeststufe und Nachtragsstufe eines Wegs, wie sie das OpenAPI-Dokument trägt (ADR-0088). Jede Form der Beschreibung liest sie von hier.
internal sealed record Wirkungsfelder(string? Wirkung, string? Mindeststufe, string? Nachtragsstufe)
{
    public static Wirkungsfelder Aus(JsonElement operation) => new(
        Text(operation, Wegtransformer.Wirkungsfeld),
        Text(operation, Wegtransformer.Mindeststufenfeld),
        Text(operation, Wegtransformer.Nachtragsstufenfeld));

    private static string? Text(JsonElement operation, string feld)
    {
        var hatFeld = operation.TryGetProperty(feld, out var wert) && wert.ValueKind == JsonValueKind.String;
        if (!hatFeld)
        {
            return null;
        }

        return wert.GetString();
    }
}
