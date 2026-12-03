using System.Text.RegularExpressions;
using KanbanE.BL.Farben;
using KanbanE.BL.Fremdtext;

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
        var wert = Einzeiler.Pruefe(text);
        if (wert is null)
        {
            return null;
        }

        var passtInDieSpalte = wert.Length <= MaximaleLaenge;
        if (!passtInDieSpalte)
        {
            return null;
        }

        return wert;
    }
}

internal static class Signalfarbe
{
    public static bool IstGueltig(string farbe) => Farbpalette.Enthaelt(farbe);
}
