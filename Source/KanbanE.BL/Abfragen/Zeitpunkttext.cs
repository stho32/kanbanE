using System.Globalization;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Abfragen;

// Der eine strenge Parser für einen Zeitpunkt mit Versatz (RFC 3339 in festen Formen, ADR-0074, ADR-0111): ASCII-Ziffern, genau ein `T`, höchstens sieben Nachkommastellen, `Z` groß oder Versatz mit
// Doppelpunkt; ohne Versatz wird nie geraten, keine Kultur des Servers. `Nachtragswunsch` (Körper) und die Filter der Spaltenwechsel (Abfrage) rufen ihn; ein zweiter Nachbau ist ein Befund.
// \z statt $, damit kein Zeilenende folgt. null heißt: kein gültiger Zeitpunkt dieser Regel (auch einer, dessen UTC-Zeit außerhalb von DateTimeOffset läge).
internal static partial class Zeitpunkttext
{
    private static readonly string[] Formen = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mm:ssK"];

    public static DateTimeOffset? Pruefe(string? roh)
    {
        var hatFesteForm = roh is not null && FesteForm().IsMatch(roh);
        var istZeitpunkt = hatFesteForm && DateTimeOffset.TryParseExact(roh, Formen, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        if (!istZeitpunkt)
        {
            return null;
        }

        return DateTimeOffset.ParseExact(roh!, Formen, CultureInfo.InvariantCulture, DateTimeStyles.None);
    }

    [GeneratedRegex(@"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,7})?(Z|[+-][0-9]{2}:[0-9]{2})\z", RegexOptions.CultureInvariant)]
    private static partial Regex FesteForm();
}
