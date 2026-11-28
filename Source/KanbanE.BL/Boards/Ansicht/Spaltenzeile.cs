namespace KanbanE.BL.Boards.Ansicht;

internal sealed record Spaltenzeile(int SpalteId, string Name, bool IstAbschluss, int Anzahl, Platzzeile? Platz);
