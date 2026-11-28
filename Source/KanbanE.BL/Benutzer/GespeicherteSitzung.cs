namespace KanbanE.BL.Benutzer;

public sealed record GespeicherteSitzung(int BenutzerId, string Anmeldename, bool IstSuperadmin, DateTimeOffset ZuletztGesehen, DateTimeOffset Ablauf);
