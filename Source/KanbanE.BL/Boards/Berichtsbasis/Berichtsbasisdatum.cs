using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Berichtsbasis;

// „Rechnen ab“: ein Kalendertag, genau JJJJ-MM-TT aus zehn ASCII-Zeichen, vom 01.01.2000 bis zum 31.12.2100 einschließlich (ADR-0085 Entscheidung 1). Den Tag prüft der eine strenge Parser `Kalendertag` (TryParseExact, invariante Kultur, zehn ASCII-Zeichen) mit der Spanne dieser Regel. Dieselbe Regel steht im Reiter
// „Berichte“ (board-berichte.js) ein zweites Mal; beide Seiten werden an den Grenzen mit dem kleinsten und größten zulässigen Wert gegengeprobt.
public static class Berichtsbasisdatum
{
    public static readonly DateOnly Fruehestens = new(2000, 1, 1);
    public static readonly DateOnly Spaetestens = new(2100, 12, 31);

    // null heißt: kein gültiger Tag dieser Regel.
    public static DateOnly? Pruefe(string? roh) => Kalendertag.Pruefe(roh, Fruehestens, Spaetestens);
}
