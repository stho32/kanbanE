namespace KanbanE.BL.Aufgaben.Commits;

internal sealed record Commitbestand(IReadOnlyList<Commitzeile> Zeilen, int HoechsteNr);
