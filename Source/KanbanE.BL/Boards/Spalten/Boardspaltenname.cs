namespace KanbanE.BL.Boards.Spalten;

// Eine Spalte eines Boards, wie die Historie sie nennt: Id, heutiger Name, ob sie inzwischen entfernt ist (der Name bleibt lesbar).
public sealed record Boardspaltenname(int Id, string Name, bool Entfernt);
