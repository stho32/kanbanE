namespace KanbanE.BL.Boards.Platzierung;

// Bearbeitbar: der Benutzer hat auf diesem Board mindestens die Stufe Bearbeiten.
public sealed record SichtbarerPlatz(string Slug, string Boardtitel, int SpalteId, string Spaltenname, bool Bearbeitbar);
