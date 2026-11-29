namespace KanbanE.BL.Boards.Ansicht;

public sealed record Suchform(string Suchtext, int Suchlaenge, int Seite, int ProSeite) : Boardauswahlform(Seite, ProSeite);
