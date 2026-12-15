using KanbanE.BL.Boards.Spalteneinstellungen;

namespace KanbanE.BL.Boards.Ansicht;

internal sealed record Spaltenzeile(int SpalteId, string Name, bool IstAbschluss, int Anzahl, Spalteneinstellung Einstellung, Platzzeile? Platz);
