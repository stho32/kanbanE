namespace KanbanE.BL.Ereignisse.Wechsel;

// Welcher Teil der Abfrage der Spaltenwechsel falsch geformt ist; der Adapter nennt dazu den Fehlercode (lesen.filter-ungueltig, lesen.cursor-ungueltig, lesen.limit-ungueltig).
public enum Wechselformgrund
{
    Filter,
    Cursor,
    Limit
}
