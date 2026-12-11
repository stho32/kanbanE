using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Spalten;

// Die Stelle, an die eine Spalte gehört: nur eine ganze JSON-Zahl ohne Bruch, Exponent und Vorzeichen im Bereich von int
// (ADR-0078 Entscheidung 3). „-1“, „1.0“, „1e2“, „9e999“ und „2147483648“ sind ungültig; Text, true und null prüft der Aufrufer
// an der JSON-Art, bevor er den Rohtext der Zahl übergibt. Die Lesung ist die der Ziffernspanne (kanonische Ziffernfolge).
public static class Spaltenindex
{
    public static int? Lies(string rohzahl)
    {
        var zahl = Ziffernspanne.Lies(new Abfragewert(rohzahl, false), vorgabe: 0, kleinste: 0, groesste: int.MaxValue);
        if (zahl is null)
        {
            return null;
        }

        return (int)zahl.Value;
    }
}
