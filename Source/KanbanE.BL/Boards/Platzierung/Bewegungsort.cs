namespace KanbanE.BL.Boards.Platzierung;

internal sealed record Bewegungsort(Spaltenort Von, Spaltenort Nach, long BisherigePosition);

internal sealed record Spaltenort(int Id, string Name);
