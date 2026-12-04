namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Hinter welcher Teilaufgabe die bewegte stehen soll: Position 0 ist der Anfang. Keine heißt: es wurde kein Ziel genannt.
internal sealed record Zielstelle(int Position, Guid? Nach)
{
    public static readonly Zielstelle Keine = new(-1, null);
    public static readonly Zielstelle AmAnfang = new(0, null);

    public bool IstGenannt => Position >= 0;
}
