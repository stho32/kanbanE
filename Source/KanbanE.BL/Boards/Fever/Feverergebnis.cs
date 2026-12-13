namespace KanbanE.BL.Boards.Fever;

// Der Ausgang der Handlung als geschlossene Menge; die Abweisungen stehen in der Reihenfolge der Prüfung (ADR-0086 Entscheidung 5): Sitzung → Board → Recht → Körper und Werte
// (vor der Sperre, im Adapter) → Zonen am gemischten Stand (unter der Sperre).
public abstract record Feverergebnis
{
    private Feverergebnis() { }

    // Felder: die Namen der geänderten Felder aus der festen Liste (fürs Protokoll, nie ein Wert).
    public sealed record Gesetzt(int BoardId, Fevereinstellung Stand, IReadOnlyList<string> Felder) : Feverergebnis;
    public sealed record Unveraendert(int BoardId, Fevereinstellung Stand) : Feverergebnis;

    public sealed record SitzungErforderlich : Feverergebnis;
    public sealed record BoardUnbekannt : Feverergebnis;
    public sealed record KeinRecht(int BoardId) : Feverergebnis;

    // Gelb liegt am gemischten Stand mit Vorgaben über Rot; geschrieben wurde nichts.
    public sealed record WertUngueltig(int BoardId, string Fehlercode) : Feverergebnis;
}
