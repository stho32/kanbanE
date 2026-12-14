using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Commits;

public abstract record Commitsergebnis
{
    private Commitsergebnis() { }

    public sealed record Hinterlegt(Aufgabenbild Aufgabe, int Angefragt, int Neue, int Uebersprungen) : Commitsergebnis;
    public sealed record Unveraendert(Aufgabenbild Aufgabe) : Commitsergebnis;
    public sealed record AnfrageUngueltig : Commitsergebnis;
    public sealed record CommitsUngueltig : Commitsergebnis;
    public sealed record ZuVieleImAufruf : Commitsergebnis;
    public sealed record AnwendungUnbekannt : Commitsergebnis;
    public sealed record ZuVieleAnDerAufgabe(Aufgabenkennung Kennung) : Commitsergebnis;
    public sealed record NichtGefunden(Aufgabenkennung Kennung) : Commitsergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Commitsergebnis;
}
