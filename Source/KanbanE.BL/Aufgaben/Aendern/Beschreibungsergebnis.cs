namespace KanbanE.BL.Aufgaben.Aendern;

public abstract record Beschreibungsergebnis
{
    private Beschreibungsergebnis() { }

    public sealed record Gueltig(Beschreibung Beschreibung) : Beschreibungsergebnis;
    public sealed record Ungueltig(Beschreibungsgrund Grund) : Beschreibungsergebnis;
}
