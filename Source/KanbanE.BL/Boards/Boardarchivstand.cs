namespace KanbanE.BL.Boards;

internal sealed record Boardarchivstand(int Id, string Slug, string Titel, bool IstGeloescht, DateTimeOffset? ArchiviertAm);
