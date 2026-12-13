namespace KanbanE.BL.Boards.Termine;

// Der Ausgang jeder der drei Handlungen an den Terminen eines Boards als geschlossene Menge; die Abweisungen stehen in der Reihenfolge der Prüfung
// (ADR-0084 Entscheidung 3: Sitzung → Board → Recht → Werte → Termin unbekannt → veraltet → Name vergeben → zu viele).
public abstract record Terminergebnis
{
    private Terminergebnis() { }

    public sealed record Angelegt(int BoardId, Termin Termin) : Terminergebnis;
    public sealed record Geaendert(int BoardId, Termin Termin) : Terminergebnis;
    public sealed record Unveraendert(int BoardId, Termin Termin) : Terminergebnis;
    public sealed record Entfernt(int BoardId, int TerminId) : Terminergebnis;

    public sealed record SitzungErforderlich : Terminergebnis;
    public sealed record BoardUnbekannt : Terminergebnis;
    public sealed record KeinRecht(int BoardId) : Terminergebnis;
    public sealed record AngabeFehlt(int BoardId) : Terminergebnis;
    public sealed record WertAbgewiesen(int BoardId, string Fehlercode) : Terminergebnis;
    public sealed record TerminUnbekannt(int BoardId) : Terminergebnis;
    public sealed record Veraltet(int BoardId) : Terminergebnis;
    public sealed record NameVergeben(int BoardId) : Terminergebnis;
    public sealed record ZuViele(int BoardId) : Terminergebnis;
}
