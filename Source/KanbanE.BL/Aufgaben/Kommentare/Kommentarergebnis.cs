using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Kommentare;

public abstract record Kommentarergebnis
{
    private Kommentarergebnis() { }

    public sealed record KommentarAngehaengt(Aufgabenkennung Kennung, Kommentar Kommentar, int Laenge) : Kommentarergebnis;
    public sealed record KommentarAbgewiesen(Kommentargrund Grund) : Kommentarergebnis;
    public sealed record KommentarOhneSichtbareAufgabe : Kommentarergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Kommentarergebnis;
}
