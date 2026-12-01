using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Signale;

internal static partial class Signalschluessel
{
    public const string Faellig = "due";

    public static string? Pruefe(string text)
    {
        var fehler = PruefeForm(text);
        if (fehler is not null)
        {
            return fehler;
        }

        var istReserviert = text is Faellig or "any";
        if (istReserviert)
        {
            return "signal.schluessel-reserviert";
        }

        return null;
    }

    public static string? PruefeForm(string text)
    {
        if (!Form().IsMatch(text))
        {
            return "signal.schluessel-ungueltig";
        }

        return null;
    }

    [GeneratedRegex(@"\A[a-z](?:[a-z0-9-]{0,22}[a-z0-9])?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}

internal static class Signalbezeichnung
{
    public const string Faellig = "Fällig";
    private const int MaximaleLaenge = 60;

    public static string? GueltigerWert(string text)
    {
        var wert = text.Trim();
        var istGueltig = wert.Length is > 0 and <= MaximaleLaenge &&
            !text.Any(zeichen => char.IsControl(zeichen) || zeichen is '\u2028' or '\u2029');
        if (!istGueltig)
        {
            return null;
        }

        return wert;
    }
}

internal static class Signalfarbe
{
    internal static readonly FrozenSet<string> Palette = new[]
    {
        "yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet",
        "indigo", "blue", "sky", "cyan", "teal", "green", "lime", "grey"
    }.ToFrozenSet(StringComparer.Ordinal);

    public static bool IstGueltig(string farbe) => Palette.Contains(farbe);
}
