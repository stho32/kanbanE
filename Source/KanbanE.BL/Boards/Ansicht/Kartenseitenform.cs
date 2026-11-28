namespace KanbanE.BL.Boards.Ansicht;

public sealed record Kartenseitenform(Kartencursor? Nach, int Limit) : Leseformergebnis;
