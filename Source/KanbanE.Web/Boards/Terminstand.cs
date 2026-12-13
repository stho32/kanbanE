using System.Globalization;
using System.Text.RegularExpressions;

namespace KanbanE.Web.Boards;

// Der gesehene Stand am `DELETE` eines Termins steht in der Adresse (`?version=n`, nie ein Körper): fehlt der Schlüssel, ist er nicht gelesen (die Handlung antwortet 400 `anfrage.ungueltig`);
// jede andere Lesart (leer, zweimal, Vorzeichen, Dezimalzahl, Leerraum, führende Null, andere Schreibweise des Namens, `version[]`, Nicht-ASCII-Ziffern, zu groß) ist ein Fehler, nie „der erste gewinnt“.
internal static partial class Terminstand
{
    public static Standlesung Lies(IQueryCollection adresse)
    {
        var nennungen = adresse.Where(eintrag => VersionsnameMitRand().IsMatch(eintrag.Key)).ToArray();
        if (nennungen.Length == 0)
        {
            return new Standlesung(null, false);
        }

        var istEindeutig = nennungen.Length == 1 && nennungen[0].Key == "version" && nennungen[0].Value.Count == 1;
        var text = nennungen[0].Value.ToString();
        var istZahl = istEindeutig && StandImText().IsMatch(text);
        if (!istZahl)
        {
            return new Standlesung(null, true);
        }

        // Was nicht in eine ganze Zahl passt, bleibt als größter Wert außerhalb des Bereichs und wird von der Handlung als ungültig abgewiesen.
        var version = long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl) ? zahl : long.MaxValue;
        return new Standlesung(version, false);
    }

    [GeneratedRegex(@"\A[1-9][0-9]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex StandImText();

    [GeneratedRegex(@"\A\s*version(\[\])?\s*\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex VersionsnameMitRand();
}

internal readonly record struct Standlesung(long? Version, bool IstUngueltig);
