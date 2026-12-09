namespace KanbanE.BL.Boards.Archivierung;

public sealed record ArchiviertesBoard(string Slug, string Titel, DateTimeOffset ArchiviertAm, ArchivierendePerson ArchiviertVon, int Karten);
