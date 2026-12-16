using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Aufgaben.Liste;

// Der Cursor der Aufgabenliste (ADR-0097 Entscheidung 2): Base64Url über „Version.Eingang“ der letzten gelieferten Zeile, höchstens 64 Zeichen, nicht signiert,
// ohne Filter und ohne Benutzer — jede Seite wird neu gegen Sichtbarkeit und Filter des Aufrufers gelesen, der Cursor schaltet nichts frei.
// Jede lesbare Zahl ist gültig (auch 0, negativ, long.MaxValue: nie ein Überlauf, höchstens eine leere Seite); was über long hinausgeht, wird auf dessen Grenze gesetzt,
// denn „Eingang < sehr groß“ trifft dieselben Zeilen wie „Eingang < long.MaxValue“.
public sealed record Aufgabencursor(long Eingang)
{
    private const int Version = 1;

    public string AlsText() => Cursortext.Kodiere(Version, Eingang);

    internal static Aufgabencursor? AusText(string text)
    {
        var zahlen = Cursortext.Lies(text, Version, 1);
        if (zahlen is null)
        {
            return null;
        }

        return new Aufgabencursor(zahlen[0]);
    }
}
