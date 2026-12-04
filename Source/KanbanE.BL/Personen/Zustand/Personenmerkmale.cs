namespace KanbanE.BL.Personen.Zustand;

public sealed record Personenmerkmale(int Id, Personenart Art, Benutzerstand Benutzer, Personenzustand Zustand);
