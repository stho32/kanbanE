using KanbanE.BL.Boards.Spalten;

namespace KanbanE.BL.Boards.Ansicht;

public sealed record Spaltensicht(int Id, string Name, bool IstAbschluss, Spalteneinstellung Einstellung, Kartenseite Seite)
{
    public int Anzahl => Seite.Anzahl;
}
