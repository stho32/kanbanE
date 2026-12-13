namespace KanbanE.BL.Transkripterfassung;

// Der Ausgang jeder der beiden Handlungen (Wählen, Zurücksetzen) als geschlossene Menge; die Abweisungen stehen in der Reihenfolge der Prüfung (ADR-0087 Entscheidung 3):
// Sitzung → Board → Recht → Körper (vor der Sperre, im Adapter) → unter der Sperre Board und Recht noch einmal. Jedes Ergebnis mit Stand trägt den Stand dieser Handlung
// aus einer Lesung unter der Sperre: Wert, Quelle und Vorgabe der Instanz.
public abstract record Transkriptergebnis
{
    private Transkriptergebnis() { }

    // Alt und Neu sind die Wörter des Verlaufs (an, aus, vorgabe), fürs Protokoll, nie ein Text aus der Anfrage.
    public sealed record Gesetzt(int BoardId, WirksamerTranskriptwert Stand, string Alt, string Neu) : Transkriptergebnis;
    public sealed record Unveraendert(int BoardId, WirksamerTranskriptwert Stand) : Transkriptergebnis;

    public sealed record SitzungErforderlich : Transkriptergebnis;
    public sealed record BoardUnbekannt : Transkriptergebnis;
    public sealed record KeinRecht(int BoardId) : Transkriptergebnis;
}
