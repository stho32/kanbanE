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

    // Wer die Einstellungen eines Boards einrichten darf (ADR-0101 Festlegung 6, zweites Schloss): eine Sitzung oder ein Key als eigene Person, nie ein Key als Agent.
    // Hier und nicht im Einstellungszugang, weil die Rechte-Schreiber es brauchen und der Einstellungszugang die Rechte schon liest (kein Ring im Topic Boards).
    public bool DarfEinrichten => Zugang == Zugangsart.Sitzung || (Zugang == Zugangsart.Key && !HandeltAlsAgent);

    // Der Wächter der Schreiber, die keinen Zugang durchlaufen (Rechte setzen und entziehen): ein Agent erreicht sie nur, wenn der Host ihn nicht abgewiesen hat — ein
    // Programmierfehler, darum ein Wurf vor jeder Abfrage statt einer Antwort an den Aufrufer.
    public void VerlangeDarfEinrichten()
    {
        if (!DarfEinrichten)
        {
            throw new InvalidOperationException("Ein Agent richtet keine Einstellung eines Boards ein; der Host hätte ihn vorher abweisen müssen.");
        }
    }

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
