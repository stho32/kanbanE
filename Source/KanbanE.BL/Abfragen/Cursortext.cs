using System.Buffers.Text;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Abfragen;

// Die eine Hülle der versionierten Cursor (ADR-0097 Entscheidung 2, ADR-0111): Base64Url über „Version.Zahl.Zahl…“, höchstens 64 Zeichen, nicht signiert, ohne Filter und ohne Benutzer.
// Jede Zahl ist kanonisch (keine führende Null, kein „+“, kein „-0“, nur ASCII-Ziffern, höchstens 19 Ziffern); was über long hinausgeht, wird auf dessen Grenze gesetzt — nie ein Überlauf.
// Was die Zahlen bedeuten und welche Grenzen sie noch haben, gehört dem Cursor, der die Hülle benutzt.
internal static partial class Cursortext
{
    private const int HoechsteLaenge = 64;

    public static string Kodiere(int version, params long[] zahlen)
    {
        var teile = new List<string> { version.ToString(CultureInfo.InvariantCulture) };
        teile.AddRange(zahlen.Select(zahl => zahl.ToString(CultureInfo.InvariantCulture)));
        return Base64Url.EncodeToString(Encoding.ASCII.GetBytes(string.Join('.', teile)));
    }

    // null heißt: kein Cursor dieser Version mit genau dieser Zahl von Feldern.
    public static long[]? Lies(string text, int version, int anzahlFelder)
    {
        var hatDieLaenge = text.Length <= HoechsteLaenge;
        var bestehtNurAusBase64UrlZeichen = hatDieLaenge && Base64UrlZeichen().IsMatch(text);
        if (!bestehtNurAusBase64UrlZeichen)
        {
            return null;
        }

        string klartext;
        try
        {
            klartext = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(text));
        }
        catch (FormatException)
        {
            return null;
        }

        return LiesKlartext(klartext, version, anzahlFelder);
    }

    private static long[]? LiesKlartext(string klartext, int version, int anzahlFelder)
    {
        var teile = klartext.Split('.');
        var hatDieForm = teile.Length == anzahlFelder + 1 && teile[0] == version.ToString(CultureInfo.InvariantCulture) && teile.All(teil => KanonischeZahl().IsMatch(teil));
        if (!hatDieForm)
        {
            return null;
        }

        return teile.Skip(1).Select(teil => (long)BigInteger.Clamp(BigInteger.Parse(teil, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture), long.MinValue, long.MaxValue)).ToArray();
    }

    [GeneratedRegex("\\A[A-Za-z0-9_-]+\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Base64UrlZeichen();

    // \z statt $, denn $ ließe ein Zeilenende hinter der Zahl durch.
    [GeneratedRegex("\\A(0|-?[1-9][0-9]{0,18})\\z", RegexOptions.CultureInvariant)]
    private static partial Regex KanonischeZahl();
}
