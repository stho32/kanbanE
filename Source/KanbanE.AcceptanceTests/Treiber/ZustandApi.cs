using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

// Der Weg „Person stilllegen und zurückholen“ (R00054): Pfad und Körper nur hier.
internal static class ZustandApi
{
    public const string Route = "/api/personen/{kuerzel}/zustand";
    public const string Stillgelegt = "stillgelegt";
    public const string Aktiv = "aktiv";
    private const string Json = "application/json";

    public static string Weg(string kuerzelImPfad) => $"/api/personen/{kuerzelImPfad}/zustand";

    public static string Koerper(string zustand) => JsonSerializer.Serialize(new { zustand });

    public static Apianfrage Setze(string kuerzelImPfad, string zustand, string? cookie, string? autorisierung = null, string? herkunft = null) =>
        Sende(kuerzelImPfad, Koerper(zustand), cookie, autorisierung, herkunft);

    public static Apianfrage Sende(string kuerzelImPfad, string koerper, string? cookie, string? autorisierung = null, string? herkunft = null,
        string inhaltstyp = Json) =>
        new(HttpMethod.Put, Weg(kuerzelImPfad), koerper, inhaltstyp, cookie, Herkunft: herkunft, Autorisierung: autorisierung, Accept: Json);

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
