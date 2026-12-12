namespace KanbanE.BL.Boards.Ansicht;

public sealed record Boarduebersichtsform(string Zustand, string Sortierung, int Seite, int ProSeite, string? Suchtext, int Suchlaenge) : Leseformergebnis;
