using System.Text.RegularExpressions;

namespace KanbanE.BL.Benutzerverwaltung;

// Ein Kürzel im Pfad trifft den Benutzer unabhängig von der Groß- und Kleinschreibung, aber nur in der Form eines Kürzels:
// jedes andere Zeichen (Nullzeichen, Leerzeichen, Schrägstrich, Sonderformen wie das Kelvin-Zeichen) trifft niemanden.
public static partial class Zielkuerzel
{
    public static string? Aus(string pfadwert)
    {
        var hatDieFormEinesKuerzels = BuchstabenOderZiffernBisAcht().IsMatch(pfadwert);
        if (!hatDieFormEinesKuerzels)
        {
            return null;
        }

        return pfadwert.ToLowerInvariant();
    }

    [GeneratedRegex(@"\A[A-Za-z0-9]{1,8}\z", RegexOptions.CultureInvariant)]
    private static partial Regex BuchstabenOderZiffernBisAcht();
}
