namespace KanbanE.BL.Boards.Ansicht;

public sealed record Kartenseite(int Anzahl, Karten Karten, Kartencursor? Weiter);
