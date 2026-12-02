namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Ein Board ohne Administrator: der Superadmin verwaltet es, bis er einen benennt.
public sealed record VerwaistesBoard(int Id, string Slug, string Titel);
