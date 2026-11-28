namespace KanbanE.BL.Benutzer;

public sealed record GespeicherteSitzung(string Anmeldename, bool IstSuperadmin, DateTimeOffset ZuletztGesehen, DateTimeOffset Ablauf);
