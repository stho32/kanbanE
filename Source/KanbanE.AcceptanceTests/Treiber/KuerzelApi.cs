using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

// Die zwei Wege des Kürzelwechsels (R00052): Folgen lesen und Wechsel senden; Pfade nur hier.
internal static class KuerzelApi
{
    public const string Folgenroute = "/api/personen/{kuerzel}/kuerzel-folgen";
    public const string Wechselroute = "/api/personen/{kuerzel}/kuerzel";
    private const string Json = "application/json";

    public static string Folgenweg(string kuerzelImPfad, string neu) =>
        $"/api/personen/{kuerzelImPfad}/kuerzel-folgen?neu={Uri.EscapeDataString(neu)}";

    public static string Wechselweg(string kuerzelImPfad) => $"/api/personen/{kuerzelImPfad}/kuerzel";

    public static Apianfrage Folgen(string kuerzelImPfad, string neu, string? cookie, string? autorisierung = null, string? herkunft = null) =>
        new(HttpMethod.Get, Folgenweg(kuerzelImPfad, neu), Cookie: cookie, Accept: Json, Autorisierung: autorisierung, Herkunft: herkunft);

    public static Apianfrage Wechsel(string kuerzelImPfad, string koerper, string? cookie, string? autorisierung = null, string? herkunft = null,
        string inhaltstyp = Json) =>
        new(HttpMethod.Put, Wechselweg(kuerzelImPfad), koerper, inhaltstyp, cookie, Herkunft: herkunft, Autorisierung: autorisierung, Accept: Json);

    public static string Bestaetigt(string neu) => JsonSerializer.Serialize(new { neu, bestaetigt = true });

    public static string Fehlercode(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var istObjekt = dokument.RootElement.ValueKind == JsonValueKind.Object;
        if (istObjekt && dokument.RootElement.TryGetProperty("fehler", out var fehler))
        {
            return fehler.GetString() ?? "";
        }

        return "";
    }

    public static IReadOnlyDictionary<string, JsonElement> Felder(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.EnumerateObject().ToDictionary(feld => feld.Name, feld => feld.Value.Clone());
    }
}
