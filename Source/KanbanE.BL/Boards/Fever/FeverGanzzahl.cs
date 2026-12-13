using System.Text.Json;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Fever;

// Eine ganze JSON-Zahl aus einer festen Liste (Perzentil, Wochentage): nur die kanonische Schreibweise ganzer Zahlen, nie Text, Bruch, Exponent, Wahrheitswert oder Liste.
internal static class FeverGanzzahl
{
    public static int? PruefeAusListe(JsonElement wert, IReadOnlyList<int> erlaubt)
    {
        var istZahl = wert.ValueKind == JsonValueKind.Number;
        if (!istZahl)
        {
            return null;
        }

        var zahl = Ziffernspanne.Lies(Abfragewert.Aus([wert.GetRawText()]), vorgabe: 0, kleinste: 0, groesste: int.MaxValue);
        var istErlaubt = zahl is not null && erlaubt.Contains((int)zahl.Value);
        if (!istErlaubt || zahl is null)
        {
            return null;
        }

        return (int)zahl.Value;
    }
}
