using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

// Der Weg „Anmeldung für einen abgebildeten Menschen einrichten“ (R00059, I0206): Pfad und Körper nur hier.
internal static class AnmeldungApi
{
    public const string Route = "/api/personen/{kuerzel}/anmeldung";
    private const string Json = "application/json";

    public static string Weg(string kuerzelImPfad) => $"/api/personen/{kuerzelImPfad}/anmeldung";

    public static string Koerper(string anmeldename, string passwort) => JsonSerializer.Serialize(new { anmeldename, passwort });

    public static Apianfrage Richte(string kuerzelImPfad, string anmeldename, string passwort, string? cookie, string? autorisierung = null,
        string? herkunft = null) =>
        Sende(kuerzelImPfad, Koerper(anmeldename, passwort), cookie, autorisierung, herkunft);

    public static Apianfrage Sende(string kuerzelImPfad, string koerper, string? cookie, string? autorisierung = null, string? herkunft = null,
        string inhaltstyp = Json) =>
        new(HttpMethod.Post, Weg(kuerzelImPfad), koerper, inhaltstyp, cookie, Herkunft: herkunft, Autorisierung: autorisierung, Accept: Json);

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
