namespace KanbanE.BL.Boards.Ansicht;

public sealed record Spaltensicht(int Id, string Name, bool IstAbschluss, Kartenseite Seite)
{
    public int Anzahl => Seite.Anzahl;
}
