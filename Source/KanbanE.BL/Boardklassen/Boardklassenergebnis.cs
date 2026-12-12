using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Der Ausgang jeder der vier Handlungen an den Klassen eines Boards als geschlossene Menge; die Abweisungen stehen in der Reihenfolge der Prüfung
// (ADR-0082 Entscheidung 5: Sitzung → Board → Recht → Form → Klasse unbekannt → Konflikte → Erwartung des Menschen).
public abstract record Boardklassenergebnis
{
    private Boardklassenergebnis() { }

    public sealed record QuelleGesetzt(int BoardId, Klassenquelle Quelle, IReadOnlyList<Klasse> Klassen) : Boardklassenergebnis;
    public sealed record QuelleUnveraendert(int BoardId, Klassenquelle Quelle, IReadOnlyList<Klasse> Klassen) : Boardklassenergebnis;
    public sealed record Angelegt(int BoardId, Klasse Klasse) : Boardklassenergebnis;
    public sealed record Geaendert(int BoardId, Klasse Klasse) : Boardklassenergebnis;
    public sealed record Unveraendert(int BoardId, Klasse Klasse) : Boardklassenergebnis;
    public sealed record Entfernt(int BoardId, string Schluessel) : Boardklassenergebnis;

    public sealed record SitzungErforderlich : Boardklassenergebnis;
    public sealed record BoardUnbekannt : Boardklassenergebnis;
    public sealed record KeinRecht(int BoardId) : Boardklassenergebnis;
    public sealed record QuelleAbgewiesen(int BoardId) : Boardklassenergebnis;
    public sealed record AngabeFehlt(int BoardId) : Boardklassenergebnis;
    public sealed record SchluesselAbgewiesen(int BoardId, string Fehlercode) : Boardklassenergebnis;
    public sealed record BezeichnungAbgewiesen(int BoardId) : Boardklassenergebnis;
    public sealed record FarbeAbgewiesen(int BoardId, string Fehlercode) : Boardklassenergebnis;
    public sealed record KlasseUnbekannt(int BoardId) : Boardklassenergebnis;
    public sealed record SchluesselVergeben(int BoardId) : Boardklassenergebnis;
    public sealed record BezeichnungVergeben(int BoardId) : Boardklassenergebnis;
    public sealed record ZuViele(int BoardId) : Boardklassenergebnis;
    public sealed record Erschoepft(int BoardId) : Boardklassenergebnis;
    public sealed record VorgabeGilt(int BoardId) : Boardklassenergebnis;
    // Der Mensch hat bestätigt, was er gesehen hat; inzwischen ist die Liste (Wechsel der Quelle) oder die Klasse (Entfernen) anders — nichts wurde geschrieben.
    public sealed record ListeGeaendert(int BoardId) : Boardklassenergebnis;
    public sealed record KlasseGeaendert(int BoardId) : Boardklassenergebnis;
}
