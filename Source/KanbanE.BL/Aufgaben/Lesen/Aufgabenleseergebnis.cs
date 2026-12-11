using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Aufgaben.Lesen;

public abstract record Aufgabenleseergebnis
{
    public sealed record AufgabeGelesen(Aufgabenbild Aufgabe, Lesemass Lesemass) : Aufgabenleseergebnis;
    public sealed record KeineSichtbareAufgabe(Aufgabenkennung? Kennung, Lesemass Lesemass) : Aufgabenleseergebnis;
    public sealed record UngueltigeAufgabenkennung : Aufgabenleseergebnis;
}
