using System.Buffers;
using System.Globalization;
using System.Text;

namespace KanbanE.BL.Ablage;

internal static class Ablagepfad
{
    internal static string? Normalisiere(string pfad, bool windows)
    {
        if (pfad.Length is 0 or > 1000 || pfad.AsSpan().Trim().Length != pfad.Length || !ZeichenSindGueltig(pfad))
        {
            return null;
        }

        return windows ? NormalisiereWindows(pfad) : NormalisiereUnix(pfad);
    }

    private static bool ZeichenSindGueltig(ReadOnlySpan<char> rest)
    {
        while (!rest.IsEmpty)
        {
            var gelesen = Rune.DecodeFromUtf16(rest, out var zeichen, out var laenge);
            if (gelesen != OperationStatus.Done || Rune.GetUnicodeCategory(zeichen) is
                UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
            {
                return false;
            }

            rest = rest[laenge..];
        }

        return true;
    }

    private static string? NormalisiereUnix(string pfad)
    {
        return pfad[0] == '/' ? VerbindeTeile("/", pfad[1..], '/', windows: false) : null;
    }

    private static string? NormalisiereWindows(string pfad)
    {
        var mitTrenner = pfad.Replace('/', '\\');
        // Die Einrichtung nimmt einen lokalen, vollständig qualifizierten Laufwerkspfad an.
        if (mitTrenner.Length < 3 || !char.IsAsciiLetter(mitTrenner[0]) || mitTrenner[1..3] != @":\")
        {
            return null;
        }

        return VerbindeTeile(mitTrenner[..3], mitTrenner[3..], '\\', windows: true);
    }

    private static string? VerbindeTeile(string wurzel, string rest, char trenner, bool windows)
    {
        var teile = new List<string>();
        foreach (var teil in rest.Split(trenner, StringSplitOptions.RemoveEmptyEntries))
        {
            if (teil == "..")
            {
                if (teile.Count > 0)
                {
                    teile.RemoveAt(teile.Count - 1);
                }
                continue;
            }

            if (teil == ".")
            {
                continue;
            }

            var name = windows ? WindowsName(teil) : teil;
            if (name is null)
            {
                return null;
            }
            teile.Add(name);
        }

        return wurzel + string.Join(trenner, teile);
    }

    private static string? WindowsName(string teil)
    {
        var name = teil.TrimEnd(' ', '.');
        if (name.Length == 0 || name.AsSpan().IndexOfAny(":<>\"|?*") >= 0)
        {
            return null;
        }

        var stamm = name.Split('.', 2)[0].TrimEnd(' ').ToUpperInvariant();
        var istGeraet = stamm is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$"
            || (stamm.Length == 4 && stamm[..3] is "COM" or "LPT" && "123456789¹²³".Contains(stamm[3]));
        return istGeraet ? null : name;
    }
}
