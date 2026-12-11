using KanbanE.BL.Benutzer.Handelnde;

namespace KanbanE.BL.Benutzer;

// Weder die Passwortpflicht noch der Zugang haben einen Vorgabewert: jede Auflösung nennt beides ausdrücklich (fail-closed, ADR-0045, ADR-0057).
// Ein Aufrufer, der den Zugang vergisst, baut keinen Sitzungsbenutzer, dem Rechte der Sitzung zufallen.
// EigenePersonId ist die Person des Benutzers; die handelnde Person einer Schreibung ist HandelndePersonId (ADR-0072). Rechte lesen nur den Benutzer.
public sealed record AngemeldeterBenutzer(int Id, string Anmeldename, string Kuerzel, bool IstSuperadmin,
    string IdHash, bool MussPasswortAendern, int? EigenePersonId, Zugangsart Zugang, Guid? KeyId = null, Handelnder? Handelnde = null)
{
    public int HandelndePersonIdPflicht =>
        HandelndePersonId ?? throw new InvalidOperationException("Der angemeldete Benutzer hat keine Person.");

    public int? HandelndePersonId
    {
        get
        {
            if (Handelnde is null)
            {
                return EigenePersonId;
            }

            return Handelnde.PersonId;
        }
    }
}
