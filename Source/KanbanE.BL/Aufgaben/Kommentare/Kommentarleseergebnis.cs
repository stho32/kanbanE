using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Aufgaben.Kommentare;

public abstract record Kommentarleseergebnis
{
    private Kommentarleseergebnis() { }

    public sealed record KommentarseiteGelesen(Aufgabenkennung Kennung, Kommentarseite Seite, Lesemass Lesemass) : Kommentarleseergebnis;
    public sealed record KommentareOhneSichtbareAufgabe(Aufgabenkennung Kennung, Lesemass Lesemass) : Kommentarleseergebnis;
}
