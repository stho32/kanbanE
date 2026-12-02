using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

public abstract record Aufgabenherkunftsergebnis
{
    private Aufgabenherkunftsergebnis() { }

    public sealed record HerkunftGeaendert(Aufgabenbild Aufgabe, int AnwendungId, int Laenge) : Aufgabenherkunftsergebnis;
    public sealed record HerkunftUnveraendert(Aufgabenbild Aufgabe) : Aufgabenherkunftsergebnis;
    public sealed record HerkunftUngueltig : Aufgabenherkunftsergebnis;
    public sealed record AnwendungUnbekannt : Aufgabenherkunftsergebnis;
    public sealed record ZuVieleHerkuenfte(Aufgabenkennung Kennung) : Aufgabenherkunftsergebnis;
    public sealed record HerkunftOhneSichtbareAufgabe(Aufgabenkennung Kennung) : Aufgabenherkunftsergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Aufgabenherkunftsergebnis;
}
