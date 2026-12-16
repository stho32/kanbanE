using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Ereignisse.Wechsel;

// Der Cursor der Spaltenwechsel (ADR-0111, Angriffsmatrix I0043 E): Zeitpunkt (UTC-Ticks) und Ereignisnummer der letzten gelieferten Zeile als „Version.Ticks.Nr“ in der Hülle Cursortext.
// Er trägt weder Filter noch Benutzer noch Board und schaltet nichts frei — jede Seite wird neu gegen Sichtbarkeit und Filter des Aufrufers gelesen.
// Jede lesbare Form ist gültig: die Ticks liegen danach im Bereich von DateTimeOffset, die Nummer im Bereich von long (höchstens eine leere Seite, nie ein Überlauf).
public sealed record Wechselcursor(DateTimeOffset Zeitpunkt, long Nr)
{
    private const int Version = 1;

    public static Wechselcursor Aus(DateTimeOffset zeitpunkt, long nr) => new(new DateTimeOffset(zeitpunkt.UtcTicks, TimeSpan.Zero), nr);

    public string AlsText() => Cursortext.Kodiere(Version, Zeitpunkt.UtcTicks, Nr);

    internal static Wechselcursor? AusText(string text)
    {
        var zahlen = Cursortext.Lies(text, Version, 2);
        if (zahlen is null)
        {
            return null;
        }

        var ticks = Math.Clamp(zahlen[0], 0L, DateTime.MaxValue.Ticks);
        return new Wechselcursor(new DateTimeOffset(ticks, TimeSpan.Zero), zahlen[1]);
    }
}
