namespace KanbanE.BL.Personen.Zustand;

public sealed record Personenmerkmale(int Id, string Name, Personenart Art, Benutzerstand Benutzer, Personenzustand Zustand);
