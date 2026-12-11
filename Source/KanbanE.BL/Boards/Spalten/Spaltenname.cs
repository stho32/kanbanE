namespace KanbanE.BL.Boards.Spalten;

// Der Name einer Spalte in Speicherform: ein Einzeiler, NFC, getrimmt, 1–100 Codepunkte.
public sealed record Spaltenname(string Wert);
