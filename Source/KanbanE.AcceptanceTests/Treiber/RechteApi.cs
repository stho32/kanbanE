using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class RechteApi
{
    public const string Json = "application/json";
    public const string Einzelroute = "/api/boards/{slug}/rechte/{kuerzel}";

    public static string Listenweg(string slug) => $"/api/boards/{slug}/rechte";

    public static string Einzelweg(string slug, string kuerzel) => $"/api/boards/{slug}/rechte/{kuerzel}";

    public static Apianfrage Liste(string slug, string? cookie, string? autorisierung = null) =>
        new(HttpMethod.Get, Listenweg(slug), Cookie: cookie, Accept: Json, Autorisierung: autorisierung);

    public static Apianfrage Setze(string slug, string kuerzel, string koerper, string? cookie, string inhaltstyp = Json,
        bool gestueckelt = false, string? autorisierung = null) =>
        new(HttpMethod.Put, Einzelweg(slug, kuerzel), koerper, inhaltstyp, cookie, Gestueckelt: gestueckelt, Autorisierung: autorisierung,
            Accept: Json);

    public static Apianfrage Entziehe(string slug, string kuerzel, string? cookie, string? autorisierung = null) =>
        new(HttpMethod.Delete, Einzelweg(slug, kuerzel), Cookie: cookie, Autorisierung: autorisierung, Accept: Json);

    public static string Stufe(string stufe) => JsonSerializer.Serialize(new { stufe });

    public static string Fehlercode(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("fehler").GetString() ?? "";
    }

    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Rechte(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var rechte = new List<IReadOnlyDictionary<string, string>>();
        foreach (var element in dokument.RootElement.GetProperty("rechte").EnumerateArray())
        {
            rechte.Add(element.EnumerateObject().ToDictionary(feld => feld.Name, feld => feld.Value.ToString()));
        }

        return rechte;
    }

    public static IReadOnlyDictionary<string, string> Felder(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.EnumerateObject().ToDictionary(feld => feld.Name, feld => feld.Value.ToString());
    }
}
