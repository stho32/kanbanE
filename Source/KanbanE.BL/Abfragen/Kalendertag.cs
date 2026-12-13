using System.Globalization;

namespace KanbanE.BL.Abfragen;

// Der eine strenge Parser für einen Kalendertag mit Spanne: genau JJJJ-MM-TT aus zehn ASCII-Zeichen, TryParseExact mit der invarianten Kultur (kein Zeitanteil, kein Leerraum, keine
// fremden Ziffern, keine Kultur des Servers). „Rechnen ab“ (Berichtsbasisdatum) und der Zieltermin der Fever-Einstellungen (Fevertermin) rufen ihn mit ihrer Spanne; ein zweiter
// Nachbau neben ihm und der Fälligkeitsregel der Aufgaben ist ein Befund (ArchitekturTests).
public static class Kalendertag
{
    // null heißt: kein gültiger Tag dieser Regel.
    public static DateOnly? Pruefe(string? roh, DateOnly fruehestens, DateOnly spaetestens)
    {
        var hatZehnAsciiZeichen = roh is { Length: 10 } && roh.All(char.IsAscii);
        if (!hatZehnAsciiZeichen || roh is null)
        {
            return null;
        }

        var istKalendertag = DateOnly.TryParseExact(roh, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gelesen);
        var liegtImBereich = istKalendertag && gelesen >= fruehestens && gelesen <= spaetestens;
        if (!liegtImBereich)
        {
            return null;
        }

        return gelesen;
    }
}
