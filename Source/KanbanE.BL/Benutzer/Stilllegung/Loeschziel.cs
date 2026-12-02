namespace KanbanE.BL.Benutzer.Stilllegung;

public sealed record Loeschziel(int Id, int PersonId, string Kuerzel, string Name, bool IstSuperadmin, bool IstGeloescht);
