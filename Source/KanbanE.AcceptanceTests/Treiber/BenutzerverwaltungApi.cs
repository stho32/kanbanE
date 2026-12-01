using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class BenutzerverwaltungApi
{
    public const string Listenweg = "/api/benutzer";
    public const string Suchweg = "/api/benutzer-suche";

    public static Apianfrage Liste(string abfrage, string? cookie, IReadOnlyList<KeyValuePair<string, string>>? koepfe = null) =>
        new(HttpMethod.Get, Listenweg + abfrage, Cookie: cookie, Accept: "application/json", Zusatzkoepfe: koepfe);

    public static Apianfrage Suche(string abfrage, string? cookie, IReadOnlyList<KeyValuePair<string, string>>? koepfe = null) =>
        new(HttpMethod.Get, Suchweg + abfrage, Cookie: cookie, Accept: "application/json", Zusatzkoepfe: koepfe);

    public static string Fehlercode(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("fehler").GetString() ?? "";
    }

    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Eintraege(Apiantwort antwort) => Liste(antwort, "eintraege");

    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Treffer(Apiantwort antwort) => Liste(antwort, "treffer");

    public static JsonValueKind ArtDesFelds(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).ValueKind;
    }

    public static IReadOnlyList<string> Feldnamen(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
    }

    public static int Zahl(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).GetInt32();
    }

    public static bool Wahrheitswert(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty(feld).GetBoolean();
    }

    private static IReadOnlyList<IReadOnlyDictionary<string, string>> Liste(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var zeilen = new List<IReadOnlyDictionary<string, string>>();
        foreach (var element in dokument.RootElement.GetProperty(feld).EnumerateArray())
        {
            zeilen.Add(element.EnumerateObject().ToDictionary(eigenschaft => eigenschaft.Name, eigenschaft => eigenschaft.Value.ToString()));
        }

        return zeilen;
    }
}
