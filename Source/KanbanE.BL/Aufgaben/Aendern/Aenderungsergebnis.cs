using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Aendern;

public abstract record Aenderungsergebnis
{
    private Aenderungsergebnis() { }

    public sealed record BeschreibungGeaendert(Aufgabenbild Aufgabe, int Laenge) : Aenderungsergebnis;
    public sealed record AufgabeUnveraendert(Aufgabenbild Aufgabe) : Aenderungsergebnis;
    public sealed record AenderungUngueltig(Beschreibungsgrund Grund) : Aenderungsergebnis;
    public sealed record AenderungOhneSichtbareAufgabe(Aufgabenkennung Kennung) : Aenderungsergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Aenderungsergebnis;
    public sealed record StandVeraltet(Aufgabenkennung Kennung) : Aenderungsergebnis;
}
