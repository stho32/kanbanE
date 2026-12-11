using KanbanE.BL.Personen;

namespace KanbanE.BL.Benutzer.Handelnde;

public sealed record Handelnder(int PersonId, string Kuerzel, string Name, Personenart Art);
