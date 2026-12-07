using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

public abstract record Teilaufgabenergebnis
{
    private Teilaufgabenergebnis() { }

    public sealed record Angelegt(Aufgabenkennung Aufgabe, Teilaufgabeneintrag Teilaufgabe, int Laenge) : Teilaufgabenergebnis;
    public sealed record Geaendert(Aufgabenkennung Aufgabe, Teilaufgabeneintrag Teilaufgabe, int Laenge) : Teilaufgabenergebnis;
    public sealed record Unveraendert(Teilaufgabeneintrag Teilaufgabe) : Teilaufgabenergebnis;
    public sealed record TextUngueltig : Teilaufgabenergebnis;
    public sealed record KennungVergeben(Aufgabenkennung Aufgabe) : Teilaufgabenergebnis;
    public sealed record ZuVieleTeilaufgaben(Aufgabenkennung Aufgabe) : Teilaufgabenergebnis;
    public sealed record StandVeraltet(Aufgabenkennung Aufgabe) : Teilaufgabenergebnis;
    public sealed record NachUnbekannt(Aufgabenkennung Aufgabe) : Teilaufgabenergebnis;
    public sealed record TeilaufgabeNichtGefunden(Aufgabenkennung Aufgabe) : Teilaufgabenergebnis;
    public sealed record AufgabeNichtGefunden : Teilaufgabenergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Aufgabe) : Teilaufgabenergebnis;
    public sealed record Entfernt(Aufgabenkennung Aufgabe, IReadOnlyList<Teilaufgabeneintrag> Teilaufgaben) : Teilaufgabenergebnis;
    public sealed record Ausgegliedert(Aufgabenkennung Aufgabe) : Teilaufgabenergebnis;
    public sealed record Wiederhergestellt(Aufgabenkennung Aufgabe, IReadOnlyList<Teilaufgabeneintrag> Teilaufgaben, int Wiederhergestellte) : Teilaufgabenergebnis;
}
