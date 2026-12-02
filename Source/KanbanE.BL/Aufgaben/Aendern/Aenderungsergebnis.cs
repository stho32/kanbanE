using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Aendern;

public abstract record Aenderungsergebnis
{
    private Aenderungsergebnis() { }

    public sealed record AufgabeGeaendert(Aufgabenbild Aufgabe, Aenderungsmass Mass) : Aenderungsergebnis;
    public sealed record AufgabeUnveraendert(Aufgabenbild Aufgabe) : Aenderungsergebnis;
    public sealed record AenderungUngueltig(Beschreibungsgrund Grund) : Aenderungsergebnis;
    public sealed record FeldUngueltig(Feldgrund Grund) : Aenderungsergebnis;
    public sealed record KlasseUnbekannt(Aufgabenkennung Kennung) : Aenderungsergebnis;
    public sealed record AenderungOhneSichtbareAufgabe(Aufgabenkennung Kennung) : Aenderungsergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Aenderungsergebnis;
    public sealed record StandVeraltet(Aufgabenkennung Kennung) : Aenderungsergebnis;
}
