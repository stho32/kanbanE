namespace KanbanE.BL.Boards.Einstellungen;

// Das Ergebnis der Vorprüfung ohne Sperre für jede Handlung an den Einstellungen eines Boards: Sitzung, Sichtbarkeit und Recht, vor dem Körper (ADR-0078 Entscheidung 8).
public abstract record Einstellungszugriff
{
    private Einstellungszugriff() { }

    public sealed record Erlaubt(int BoardId) : Einstellungszugriff;
    public sealed record SitzungErforderlich : Einstellungszugriff;
    public sealed record BoardUnbekannt : Einstellungszugriff;
    public sealed record KeinRecht(int BoardId) : Einstellungszugriff;
}
