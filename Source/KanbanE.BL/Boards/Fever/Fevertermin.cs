using System.Text.Json;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Fever;

// Der Zieltermin: ein Kalendertag, genau JJJJ-MM-TT, vom 01.01.2000 bis zum 31.12.2100 — eigenes Datum der Einstellung, kein Verweis auf einen Termin (PO #81 (1)). Ein Tag vor „Rechnen ab“
// oder in der Vergangenheit ist zulässig. Den Tag prüft der eine strenge Parser `Kalendertag`; nur JSON-null (nicht „“) setzt zurück.
public static class Fevertermin
{
    public static readonly DateOnly Fruehestens = new(2000, 1, 1);
    public static readonly DateOnly Spaetestens = new(2100, 12, 31);

    // null heißt: kein zulässiger Zieltermin.
    public static DateOnly? Pruefe(JsonElement wert)
    {
        var istText = wert.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return null;
        }

        return Kalendertag.Pruefe(wert.GetString(), Fruehestens, Spaetestens);
    }

    public static string Text(DateOnly tag) => tag.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
