using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Spaltenwechsel;

public abstract record Wechselergebnis
{
    public sealed record Gelesen(Spaltenwechselseite Seite, Wechselabfrage Abfrage, Lesemass Mass) : Wechselergebnis;
    public sealed record FormFalsch(Wechselformgrund Grund) : Wechselergebnis;
    // Das Board gibt es nicht oder der Aufrufer sieht es nicht (archiviert und gelöscht zählen dazu): eine Antwort für alle.
    public sealed record BoardUnbekannt : Wechselergebnis;
}
