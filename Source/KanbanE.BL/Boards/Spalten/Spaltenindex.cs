using System.Globalization;

namespace KanbanE.BL.Boards.Spalten;

// Die Stelle, an die eine Spalte gehört: nur eine ganze JSON-Zahl ohne Bruch, Exponent und Vorzeichen im Bereich von int
// (ADR-0078 Entscheidung 3). „-1“, „1.0“, „1e2“, „9e999“ und „2147483648“ sind ungültig; Text, true und null prüft der Aufrufer
// an der JSON-Art, bevor er den Rohtext der Zahl übergibt.
public static class Spaltenindex
{
    public static int? Lies(string rohzahl)
    {
        var hatNurZiffern = rohzahl.Length > 0 && rohzahl.Length <= 10 && rohzahl.All(char.IsAsciiDigit);
        var hatFuehrendeNull = rohzahl.Length > 1 && rohzahl[0] == '0';
        if (!hatNurZiffern || hatFuehrendeNull)
        {
            return null;
        }

        var passt = int.TryParse(rohzahl, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl);
        if (!passt)
        {
            return null;
        }

        return zahl;
    }
}
