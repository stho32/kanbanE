using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Aufgaben.Liste;

public abstract record Aufgabenseitenergebnis
{
    public sealed record Gelesen(Aufgabenseite Seite, Aufgabenabfrage Abfrage, Lesemass Mass) : Aufgabenseitenergebnis;
    public sealed record FormFalsch(Aufgabenformgrund Grund) : Aufgabenseitenergebnis;
    // Das Board gibt es nicht oder der Aufrufer sieht es nicht (archiviert und gelöscht zählen dazu): eine Antwort für alle drei.
    public sealed record BoardUnbekannt : Aufgabenseitenergebnis;
    public sealed record SpalteUnbekannt : Aufgabenseitenergebnis;
    // Klasse, Signal oder Zuständige gibt es nicht (für den Aufrufer): 400 wie ein Formfehler des Filters.
    public sealed record FilterwertUnbekannt : Aufgabenseitenergebnis;
}
