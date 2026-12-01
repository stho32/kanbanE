using System.Text.RegularExpressions;

namespace KanbanE.Tools.Lizenzen;

internal static class Schriftfamilien
{
    private static readonly Regex Fontsource = new(@"^(?<familie>ibm-plex-(?:sans|mono))-[a-z]+(?:-[a-z]+)*-[0-9]+-(?:normal|italic)\.woff2$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static string[] Lies(IEnumerable<string> dateinamen)
    {
        var familien = dateinamen.Select(LiesFamilie).Distinct(StringComparer.Ordinal);
        return familien.Order(StringComparer.Ordinal).ToArray();
    }

    private static string LiesFamilie(string dateiname)
    {
        var fund = Fontsource.Match(dateiname);
        return fund.Groups["familie"].Value switch
        {
            "ibm-plex-sans" => "IBM Plex Sans",
            "ibm-plex-mono" => "IBM Plex Mono",
            _ => throw new InvalidDataException($"Keine Schriftfamilie mit belegter Lizenz für [{dateiname}].")
        };
    }
}
