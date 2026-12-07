using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Zustaendige;

public abstract record Zustaendigenergebnis
{
    private Zustaendigenergebnis() { }

    public sealed record ZustaendigeGeaendert(Aufgabenbild Aufgabe, int PersonId) : Zustaendigenergebnis;
    public sealed record ZustaendigeUnveraendert(Aufgabenbild Aufgabe) : Zustaendigenergebnis;
    public sealed record KuerzelUngueltig : Zustaendigenergebnis;
    public sealed record PersonUnbekannt(Aufgabenkennung Kennung) : Zustaendigenergebnis;
    public sealed record PersonStillgelegt(Aufgabenkennung Kennung) : Zustaendigenergebnis;
    public sealed record ZuVieleZustaendige(Aufgabenkennung Kennung) : Zustaendigenergebnis;
    public sealed record ZustaendigeOhneSichtbareAufgabe(Aufgabenkennung Kennung) : Zustaendigenergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Zustaendigenergebnis;
}
