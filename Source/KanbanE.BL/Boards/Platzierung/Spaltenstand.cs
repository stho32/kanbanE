namespace KanbanE.BL.Boards.Platzierung;

// Eine Spalte eines Boards mit dem, was die Wahl der Spalten eines Zuges braucht (Folgespalte); `Entfernt` heißt: nicht mehr aktiv.
internal sealed record Spaltenstand(int Id, string Name, int Position, bool Entfernt);
