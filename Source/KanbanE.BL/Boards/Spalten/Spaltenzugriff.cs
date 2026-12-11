namespace KanbanE.BL.Boards.Spalten;

// Das Ergebnis der Vorprüfung ohne Sperre: Sitzung, Sichtbarkeit und Recht (vor dem Körper, ADR-0078 Entscheidung 8).
public abstract record Spaltenzugriff
{
    private Spaltenzugriff() { }

    public sealed record Erlaubt(int BoardId) : Spaltenzugriff;
    public sealed record SitzungErforderlich : Spaltenzugriff;
    public sealed record BoardUnbekannt : Spaltenzugriff;
    public sealed record KeinRecht(int BoardId) : Spaltenzugriff;
}
