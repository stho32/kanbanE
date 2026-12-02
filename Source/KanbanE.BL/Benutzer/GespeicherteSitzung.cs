namespace KanbanE.BL.Benutzer;

public sealed record GespeicherteSitzung(int BenutzerId, string Anmeldename, string Kuerzel, bool IstSuperadmin,
    DateTimeOffset ZuletztGesehen, DateTimeOffset Ablauf, bool MussPasswortAendern, int? PersonId = null);
