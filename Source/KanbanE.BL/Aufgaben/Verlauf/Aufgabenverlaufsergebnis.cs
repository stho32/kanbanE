using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Verlauf;

public abstract record Aufgabenverlaufsergebnis(Aufgabenkennung Kennung, Lesemass Lesemass)
{
    public sealed record VerlaufGelesen(Aufgabenkennung Kennung, Verlaufsseite Seite, Lesemass Lesemass, int Limit) : Aufgabenverlaufsergebnis(Kennung, Lesemass);

    // Für eine Aufgabe, die es nicht gibt, und eine, die der Aufrufer nicht sieht, gleich.
    public sealed record VerlaufOhneSichtbareAufgabe(Aufgabenkennung Kennung, Lesemass Lesemass) : Aufgabenverlaufsergebnis(Kennung, Lesemass);
}
