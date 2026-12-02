namespace KanbanE.BL.Boards.Rechte;

public sealed record Rechtzeile(int BenutzerId, Boardstufe Stufe, DateTimeOffset Seit);
