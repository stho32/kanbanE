using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Kommentare;

public abstract record Kommentarergebnis
{
    private Kommentarergebnis() { }

    public sealed record Angehaengt(Aufgabenkennung Kennung, Kommentar Kommentar, int Laenge) : Kommentarergebnis;
    public sealed record Ungueltig(Kommentargrund Grund) : Kommentarergebnis;
    public sealed record NichtGefunden : Kommentarergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Kommentarergebnis;
}
