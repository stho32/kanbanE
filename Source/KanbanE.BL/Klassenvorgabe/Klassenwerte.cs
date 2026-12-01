using System.Text.RegularExpressions;
using KanbanE.BL.Farben;

namespace KanbanE.BL.Klassenvorgabe;

internal static partial class Klassenschluessel
{
    public static string? Pruefe(string text)
    {
        var hatGueltigeForm = Form().IsMatch(text);
        if (!hatGueltigeForm)
        {
            return "klasse.schluessel-ungueltig";
        }

        if (text == "none")
        {
            return "klasse.schluessel-reserviert";
        }

        return null;
    }

    [GeneratedRegex(@"\A[a-z](?:[a-z0-9-]{0,22}[a-z0-9])?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}

internal static class Klassenbezeichnung
{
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

internal static partial class Klassenfarbe
{
    public static (string? Wert, string? Fehlercode) Pruefe(string text, Klassenthemen themen)
    {
        var istPalettenfarbe = Farbpalette.Enthaelt(text);
        if (istPalettenfarbe)
        {
            return (text, null);
        }

        var hatHexform = Hexform().IsMatch(text);
        if (!hatHexform)
        {
            return (null, "klasse.farbe-ungueltig");
        }

        var farbe = Srgb.AusHex(text);
        var kontrast = Kontrastprobe.Pruefe(farbe, themen);
        if (!kontrast.Besteht)
        {
            return (null, "klasse.farbe-kontrast");
        }

        return (text.ToLowerInvariant(), null);
    }

    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Hexform();
}
