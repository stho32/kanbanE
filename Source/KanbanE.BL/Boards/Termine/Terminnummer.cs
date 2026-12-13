using System.Globalization;

namespace KanbanE.BL.Boards.Termine;

// Die Id eines Termins aus der Adresse (Angriffsmatrix I0079 B3, B4): ASCII-Ziffern ohne Vorzeichen und ohne führende Null, höchstens 9 Stellen — genau eine Schreibweise je Zeile,
// geprüft vor jeder Abfrage. Nie `\d`, `char.IsDigit` oder eine Kulturzahl: Vollbreite und arabisch-indische Ziffern sind keine Id.
public static class Terminnummer
{
    private const int HoechsteStellen = 9;

    public static int? Lies(string pfadwert)
    {
        var hatErlaubteLaenge = pfadwert.Length is >= 1 and <= HoechsteStellen;
        if (!hatErlaubteLaenge)
        {
            return null;
        }

        var hatNurAsciiZiffern = pfadwert.AsSpan().IndexOfAnyExceptInRange('0', '9') < 0;
        var hatFuehrendeNull = pfadwert[0] == '0';
        if (!hatNurAsciiZiffern || hatFuehrendeNull)
        {
            return null;
        }

        return int.Parse(pfadwert, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
