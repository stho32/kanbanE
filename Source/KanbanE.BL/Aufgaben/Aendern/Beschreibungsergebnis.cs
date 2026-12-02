namespace KanbanE.BL.Aufgaben.Aendern;

public abstract record Beschreibungsergebnis
{
    private Beschreibungsergebnis() { }

    public sealed record BeschreibungGueltig(Aufgabenbeschreibung Beschreibung) : Beschreibungsergebnis;
    public sealed record BeschreibungUngueltig(Beschreibungsgrund Grund) : Beschreibungsergebnis;
}
