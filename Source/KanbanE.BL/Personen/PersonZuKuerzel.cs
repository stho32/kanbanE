namespace KanbanE.BL.Personen;

public sealed record PersonZuKuerzel(int Id, string Kuerzel, string Name, Personenart Art, DateTimeOffset? StillgelegtAm);
