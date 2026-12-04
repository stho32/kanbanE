using System.Text.Json;

namespace KanbanE.BL.Boards.Ansicht;

internal static class Kartenmetadatenjson
{
    public static Kartenlabels Labels(string? json) => new(LiesListe(json, zeile => Text(zeile, "label")));

    public static Kartenherkuenfte Herkunft(string? json) =>
        new(LiesListe(json, zeile => new Kartenherkunft(Text(zeile, "anwendung"), Text(zeile, "verweis"))));

    private static T[] LiesListe<T>(string? json, Func<JsonElement, T> liesEintrag)
    {
        if (json is null)
        {
            return [];
        }

        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.EnumerateArray().Select(liesEintrag).ToArray();
    }

    private static string Text(JsonElement zeile, string feld)
    {
        var text = zeile.GetProperty(feld).GetString();
        if (text is null)
        {
            throw new JsonException($"Kartenmetadatum {feld} fehlt.");
        }

        return text;
    }
}
