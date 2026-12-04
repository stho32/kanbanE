using System.Data.Common;
using System.Text.Json;

namespace KanbanE.BL.Boards.Ansicht;

internal static class Kartenmetadatenjson
{
    public static Kartenlabels Labels(DbDataReader leser, int feld) => new(LiesListe(leser, feld, zeile => Text(zeile, "label")));

    public static Kartenherkuenfte Herkunft(DbDataReader leser, int feld) =>
        new(LiesListe(leser, feld, zeile => new Kartenherkunft(Text(zeile, "anwendung"), Text(zeile, "verweis"))));

    private static T[] LiesListe<T>(DbDataReader leser, int feld, Func<JsonElement, T> liesEintrag)
    {
        if (leser.IsDBNull(feld))
        {
            return [];
        }

        var json = leser.GetString(feld);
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
