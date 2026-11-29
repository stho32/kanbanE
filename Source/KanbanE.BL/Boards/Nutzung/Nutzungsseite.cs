namespace KanbanE.BL.Boards.Nutzung;

public sealed record Nutzungsseite(IReadOnlyList<Nutzungszeile> Zeilen, bool HatWeitere, long GelieferteZeilen);
