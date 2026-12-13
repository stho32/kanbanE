namespace KanbanE.BL.Boards.Anwendungen;

// Der Ausgang von Binden und Lösen als geschlossene Menge; die Abweisungen stehen in der Reihenfolge der Prüfung (ADR-0083 Entscheidung 3: Sitzung → Form des Kürzels → Board → Recht →
// Register → Stand der Anwendung). `Unveraendert` und `Geloest` tragen die Anwendung, die gemeint war; `Unveraendert` schreibt nichts, meldet nichts, und die Liste zeigt den Stand danach.
public abstract record Anwendungsbindungsergebnis
{
    private Anwendungsbindungsergebnis() { }

    public sealed record Gebunden(int BoardId, int AnwendungId, Anwendungsbindungsliste Anwendungen) : Anwendungsbindungsergebnis;
    public sealed record Geloest(int BoardId, int AnwendungId, Anwendungsbindungsliste Anwendungen) : Anwendungsbindungsergebnis;
    public sealed record Unveraendert(int BoardId, int AnwendungId, Anwendungsbindungsliste Anwendungen) : Anwendungsbindungsergebnis;

    public sealed record SitzungErforderlich : Anwendungsbindungsergebnis;
    public sealed record KuerzelUngueltig(string Fehlercode) : Anwendungsbindungsergebnis;
    public sealed record BoardUnbekannt : Anwendungsbindungsergebnis;
    public sealed record KeinRecht(int BoardId) : Anwendungsbindungsergebnis;
    public sealed record AnwendungUnbekannt(int BoardId) : Anwendungsbindungsergebnis;
    public sealed record AnwendungAusgetauscht(int BoardId) : Anwendungsbindungsergebnis;
}
