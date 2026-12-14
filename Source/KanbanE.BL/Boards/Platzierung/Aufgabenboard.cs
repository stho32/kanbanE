namespace KanbanE.BL.Boards.Platzierung;

// Ein sichtbares Board einer Aufgabe der Liste mit der Spalte, in der sie dort liegt.
public sealed record Aufgabenboard(string Slug, string Titel, int SpalteId, string Spaltenname);
