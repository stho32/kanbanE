using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Kommentare;

public abstract record Kommentarergebnis
{
    private Kommentarergebnis() { }

    public sealed record KommentarAngehaengt(Aufgabenkennung Kennung, Kommentar Kommentar, int Laenge) : Kommentarergebnis;
    public sealed record KommentarAbgewiesen(Kommentargrund Grund) : Kommentarergebnis;
    public sealed record KommentarOhneSichtbareAufgabe : Kommentarergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Kommentarergebnis;

    // Ab hier nur mit gesetztem Wunsch `zeitpunkt` (ADR-0080): nach Sicht und Bearbeitungsrecht, in dieser Reihenfolge; die Kennung ist sichtbar.
    public sealed record OhneNachtragsrecht(Aufgabenkennung Kennung) : Kommentarergebnis;
    public sealed record ZeitpunktAbgewiesen(string Grund, Aufgabenkennung Kennung) : Kommentarergebnis;
    public sealed record ZeitpunktVorDerAnlage(Aufgabenkennung Kennung) : Kommentarergebnis;
}
