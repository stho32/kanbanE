using System.Globalization;

namespace KanbanE.BL.Aufgaben.Aendern;

// Ein Kalendertag ohne Uhrzeit und ohne Zeitzone, genau JJJJ-MM-TT; die Kultur des Servers spielt keine Rolle. TryParseExact mit der
// invarianten Kultur nimmt weder fremde Ziffern noch Leerraum, Vorzeichen oder Zeitanteil an (Angriffsmatrix I0101 FA1).
internal static class Faelligkeitsregel
{
    public static DateOnly? Pruefe(string roh)
    {
        var istKalendertag = DateOnly.TryParseExact(roh, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tag);
        if (!istKalendertag)
        {
            return null;
        }

        return tag;
    }
}
