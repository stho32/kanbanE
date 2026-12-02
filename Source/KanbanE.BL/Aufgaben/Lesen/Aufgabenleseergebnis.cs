using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Aufgaben.Lesen;

public abstract record Aufgabenleseergebnis
{
    public sealed record Gelesen(Aufgabenbild Aufgabe, Lesemass Lesemass) : Aufgabenleseergebnis;
    public sealed record NichtGefunden(Aufgabenkennung Kennung, Lesemass Lesemass) : Aufgabenleseergebnis;
    public sealed record KennungUngueltig : Aufgabenleseergebnis;
}
