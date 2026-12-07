namespace KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;

// Eingerichtet trägt die Ids für die Protokollzeile; die Antwort des Wegs nennt sie nie.
public abstract record Anmeldungseinrichtung
{
    private Anmeldungseinrichtung() { }

    public sealed record Eingerichtet(string Kuerzel, string Anmeldename, int BenutzerId, int PersonId) : Anmeldungseinrichtung;
    public sealed record KeinRecht : Anmeldungseinrichtung;
    public sealed record Ungueltig(string Fehlercode) : Anmeldungseinrichtung;
    public sealed record Unbekannt : Anmeldungseinrichtung;
    public sealed record Abgewiesen(string Fehlercode) : Anmeldungseinrichtung;
}
