namespace KanbanE.BL.Benutzer;

// Die Passwortpflicht hat keinen Vorgabewert: jede Auflösung nennt sie ausdrücklich (fail-closed, ADR-0045).
public sealed record AngemeldeterBenutzer(int Id, string Anmeldename, string Kuerzel, bool IstSuperadmin,
    string IdHash, bool MussPasswortAendern, int? PersonId = null, Zugangsart Zugang = Zugangsart.Sitzung, Guid? KeyId = null);
