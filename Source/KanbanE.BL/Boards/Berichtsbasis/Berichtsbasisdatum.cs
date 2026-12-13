using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Boards.Berichtsbasis;

// „Rechnen ab“: ein Kalendertag, genau JJJJ-MM-TT aus zehn ASCII-Zeichen, vom 01.01.2000 bis zum 31.12.2100 einschließlich (ADR-0085 Entscheidung 1). Den einen strengen Parser des Hauses stellt
// Faelligkeitsregel (invariante Kultur, kein Zeitanteil, kein Leerraum, keine fremden Ziffern); hier kommen die Länge, die ASCII-Probe und der Bereich dazu. Dieselbe Regel steht im Reiter
// „Berichte“ (board-berichte.js) ein zweites Mal; beide Seiten werden an den Grenzen mit dem kleinsten und größten zulässigen Wert gegengeprobt.
public static class Berichtsbasisdatum
{
    public static readonly DateOnly Fruehestens = new(2000, 1, 1);
    public static readonly DateOnly Spaetestens = new(2100, 12, 31);

    // null heißt: kein gültiger Tag dieser Regel.
    public static DateOnly? Pruefe(string? roh)
    {
        var hatZehnAsciiZeichen = roh is { Length: 10 } && roh.All(char.IsAscii);
        if (!hatZehnAsciiZeichen || roh is null)
        {
            return null;
        }

        var tag = Faelligkeitsregel.Pruefe(roh);
        var liegtImBereich = tag is DateOnly gelesen && gelesen >= Fruehestens && gelesen <= Spaetestens;
        if (!liegtImBereich)
        {
            return null;
        }

        return tag;
    }
}
