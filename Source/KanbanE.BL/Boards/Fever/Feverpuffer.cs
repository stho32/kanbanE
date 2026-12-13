using System.Text.Json;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Fever;

// Der Puffer: eine ganze JSON-Zahl von 1 bis 3650, in Tagen der gewählten Woche (5 Arbeitstage oder 7 Kalendertage). Leer („kein Puffer“) ist nur JSON-null, nie 0 oder Text.
public static class Feverpuffer
{
    public const int Kleinster = 1;
    public const int Groesster = 3650;

    // null heißt: kein zulässiger Puffer.
    public static int? Pruefe(JsonElement wert)
    {
        var istZahl = wert.ValueKind == JsonValueKind.Number;
        if (!istZahl)
        {
            return null;
        }

        var tage = Ziffernspanne.Lies(Abfragewert.Aus([wert.GetRawText()]), vorgabe: 0, kleinste: Kleinster, groesste: Groesster);
        if (tage is null)
        {
            return null;
        }

        return (int)tage.Value;
    }
}
