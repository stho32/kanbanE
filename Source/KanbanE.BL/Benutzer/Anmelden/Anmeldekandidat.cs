namespace KanbanE.BL.Benutzer.Anmelden;

public sealed record Anmeldekandidat(int Id, string Anmeldename, Passworthash Hash);
