using KanbanE.BL.Benutzer.Handelnde;

namespace KanbanE.BL.Benutzer;

// Weder die Passwortpflicht noch der Zugang haben einen Vorgabewert: jede Auflösung nennt beides ausdrücklich (fail-closed, ADR-0045, ADR-0057).
// Ein Aufrufer, der den Zugang vergisst, baut keinen Sitzungsbenutzer, dem Rechte der Sitzung zufallen.
// EigenePersonId ist die Person des Benutzers; die handelnde Person einer Schreibung ist HandelndePersonId (ADR-0072). Rechte lesen nur den Benutzer.
public sealed record AngemeldeterBenutzer(int Id, string Anmeldename, string Kuerzel, bool IstSuperadmin,
    string IdHash, bool MussPasswortAendern, int? EigenePersonId, Zugangsart Zugang, Guid? KeyId = null, Handelnder? Handelnde = null)
{
    // Die einzige Lesestelle der Art der handelnden Person für Agentenregeln (ADR-0101 Festlegung 1): ein Key mit Handelndem — ohne Kopf oder mit dem eigenen
    // Kürzel ist Handelnde null, und der Benutzer des Keys handelt selbst. Rechte, Sichtbarkeit und Instanzrecht lesen es nie (A00120 Invariante 3).
    public bool HandeltAlsAgent => Zugang == Zugangsart.Key && Handelnde is not null;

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
