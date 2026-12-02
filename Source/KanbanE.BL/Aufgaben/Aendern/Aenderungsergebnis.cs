using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Aendern;

public abstract record Aenderungsergebnis
{
    private Aenderungsergebnis() { }

    public sealed record Geaendert(Aufgabenbild Aufgabe, int Laenge) : Aenderungsergebnis;
    public sealed record Unveraendert(Aufgabenbild Aufgabe) : Aenderungsergebnis;
    public sealed record Ungueltig(Beschreibungsgrund Grund) : Aenderungsergebnis;
    public sealed record NichtGefunden(Aufgabenkennung Kennung) : Aenderungsergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Aenderungsergebnis;
    public sealed record Veraltet(Aufgabenkennung Kennung) : Aenderungsergebnis;
}
