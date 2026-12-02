using System.Globalization;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Aufgaben.Aendern;

// Ein Kalendertag ohne Uhrzeit und ohne Zeitzone, genau JJJJ-MM-TT mit ASCII-Ziffern; die Kultur des Servers spielt keine Rolle.
internal static partial class Faelligkeitsregel
{
    public static DateOnly? Pruefe(string roh)
    {
        var hatDieForm = Form().IsMatch(roh);
        if (!hatDieForm)
        {
            return null;
        }

        var istKalendertag = DateOnly.TryParseExact(roh, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tag);
        if (!istKalendertag)
        {
            return null;
        }

        return tag;
    }

    [GeneratedRegex(@"\A[0-9]{4}-[0-9]{2}-[0-9]{2}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
