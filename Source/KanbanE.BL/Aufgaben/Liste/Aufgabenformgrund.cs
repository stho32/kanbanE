namespace KanbanE.BL.Aufgaben.Liste;

// Welcher Teil der Abfrage der Liste falsch geformt ist; der Adapter nennt dazu den Fehlercode (lesen.filter-ungueltig, lesen.limit-ungueltig, lesen.cursor-ungueltig).
public enum Aufgabenformgrund
{
    Filter,
    Cursor,
    Limit
}
