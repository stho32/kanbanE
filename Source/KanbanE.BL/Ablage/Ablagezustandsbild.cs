namespace KanbanE.BL.Ablage;

public sealed record Ablagezustandsbild(bool Erreichbar, bool Schreibbar, DateTimeOffset? GeprueftAm);
