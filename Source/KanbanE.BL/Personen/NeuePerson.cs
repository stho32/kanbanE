namespace KanbanE.BL.Personen;

public sealed record NeuePerson(string Kuerzel, string Name, Personenart Art, DateTimeOffset AngelegtAm, int? AngelegtVonBenutzerId);
