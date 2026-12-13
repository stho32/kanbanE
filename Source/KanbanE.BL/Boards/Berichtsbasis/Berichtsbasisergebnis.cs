namespace KanbanE.BL.Boards.Berichtsbasis;

// Der Ausgang jeder der beiden Handlungen als geschlossene Menge; die Abweisungen stehen in der Reihenfolge der Prüfung (ADR-0085 Entscheidung 5:
// Sitzung → Board → Recht → Körper und Wert (vor der Sperre, im Adapter) → Spalte).
public abstract record Berichtsbasisergebnis
{
    private Berichtsbasisergebnis() { }

    public sealed record Gesetzt(int BoardId, Berichtsbasisstand Stand) : Berichtsbasisergebnis;
    public sealed record Unveraendert(int BoardId, Berichtsbasisstand Stand) : Berichtsbasisergebnis;

    public sealed record SitzungErforderlich : Berichtsbasisergebnis;
    public sealed record BoardUnbekannt : Berichtsbasisergebnis;
    public sealed record KeinRecht(int BoardId) : Berichtsbasisergebnis;
    // Fremde, entfernte und erfundene Spalte sind ein Ausgang: kein Orakel über Boards und Spalten.
    public sealed record SpalteUnbekannt(int BoardId) : Berichtsbasisergebnis;
}
