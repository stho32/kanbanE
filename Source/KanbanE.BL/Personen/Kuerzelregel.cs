using System.Text.RegularExpressions;

namespace KanbanE.BL.Personen;

public static partial class Kuerzelregel
{
    public static bool IstGueltig(string kuerzel)
    {
        return KleinbuchstabenOderZiffernBisAcht().IsMatch(kuerzel);
    }

    [GeneratedRegex(@"\A[a-z0-9]{1,8}\z", RegexOptions.CultureInvariant)]
    private static partial Regex KleinbuchstabenOderZiffernBisAcht();
}
