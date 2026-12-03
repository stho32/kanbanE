namespace KanbanE.BL.Personen.Kuerzelwechsel;

internal sealed record Kuerzelziel(int PersonId, string Kuerzel, string Name, Personenart Art, int? BenutzerId);
