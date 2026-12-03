using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Aufgabensignale;

public abstract record Aufgabensignalergebnis
{
    private Aufgabensignalergebnis() { }

    public sealed record SignalGeaendert(Aufgabenbild Aufgabe, int SignalId) : Aufgabensignalergebnis;
    public sealed record SignalUnveraendert(Aufgabenbild Aufgabe) : Aufgabensignalergebnis;
    public sealed record SchluesselUngueltig : Aufgabensignalergebnis;
    public sealed record SignalEingebaut : Aufgabensignalergebnis;
    public sealed record SignalUnbekannt : Aufgabensignalergebnis;
    public sealed record ZuVieleSignale(Aufgabenkennung Kennung) : Aufgabensignalergebnis;
    public sealed record SignalOhneSichtbareAufgabe(Aufgabenkennung Kennung) : Aufgabensignalergebnis;
    public sealed record OhneBearbeitungsrecht(Aufgabenkennung Kennung) : Aufgabensignalergebnis;
}
