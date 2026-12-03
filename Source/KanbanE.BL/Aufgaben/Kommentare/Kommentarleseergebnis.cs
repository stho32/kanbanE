using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Aufgaben.Kommentare;

public abstract record Kommentarleseergebnis
{
    private Kommentarleseergebnis() { }

    public sealed record SeiteGelesen(Aufgabenkennung Kennung, Kommentarseite Seite, Lesemass Lesemass) : Kommentarleseergebnis;
    public sealed record NichtGefunden(Aufgabenkennung Kennung, Lesemass Lesemass) : Kommentarleseergebnis;
}
