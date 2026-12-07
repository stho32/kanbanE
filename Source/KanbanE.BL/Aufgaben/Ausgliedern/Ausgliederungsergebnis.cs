using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Ausgliedern;

public abstract record Ausgliederungsergebnis
{
    private Ausgliederungsergebnis() { }

    public sealed record Ausgegliedert(AngelegteAufgabe Aufgabe, Aufgabenkennung Quelle, Guid Teilaufgabe) : Ausgliederungsergebnis;
    public sealed record AufgabeNichtGefunden : Ausgliederungsergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Quelle) : Ausgliederungsergebnis;
    public sealed record BoardNichtGefunden(Aufgabenkennung Quelle) : Ausgliederungsergebnis;
    public sealed record UnzulaessigeSpalte(Aufgabenkennung Quelle) : Ausgliederungsergebnis;
    public sealed record TeilaufgabeNichtGefunden(Aufgabenkennung Quelle) : Ausgliederungsergebnis;
    public sealed record Veraltet(Aufgabenkennung Quelle) : Ausgliederungsergebnis;
    public sealed record TextUngueltig(Aufgabenkennung Quelle) : Ausgliederungsergebnis;
}
