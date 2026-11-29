namespace KanbanE.BL.Benutzer;

public sealed record AngemeldeterBenutzer(int Id, string Anmeldename, string Kuerzel, bool IstSuperadmin, string IdHash, int? PersonId = null);
