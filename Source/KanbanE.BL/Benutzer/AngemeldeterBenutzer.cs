namespace KanbanE.BL.Benutzer;

// Weder die Passwortpflicht noch der Zugang haben einen Vorgabewert: jede Auflösung nennt beides ausdrücklich (fail-closed, ADR-0045, ADR-0057).
// Ein Aufrufer, der den Zugang vergisst, baut keinen Sitzungsbenutzer, dem Rechte der Sitzung zufallen.
public sealed record AngemeldeterBenutzer(int Id, string Anmeldename, string Kuerzel, bool IstSuperadmin,
    string IdHash, bool MussPasswortAendern, int? PersonId, Zugangsart Zugang, Guid? KeyId = null);
