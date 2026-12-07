using System.Globalization;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

public static class Verlaufsgrenze
{
    public const int Vorgabe = 20;
    public const int Hoechstens = 100;

    // Liefert die Zahl der höchstens zu lesenden Verlaufseinträge oder null, wenn die Angabe ungültig ist.
    public static int? Pruefe(Abfragewert limit)
    {
        if (limit.KommtMehrfach)
        {
            return null;
        }

        if (limit.Text is null)
        {
            return Vorgabe;
        }

        return ZahlInDerSpanne(limit.Text);
    }

    private static int? ZahlInDerSpanne(string text)
    {
        var istZiffernfolge = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl);
        var liegtInDerSpanne = istZiffernfolge && zahl >= 1 && zahl <= Hoechstens;
        if (!liegtInDerSpanne)
        {
            return null;
        }

        return zahl;
    }
}
