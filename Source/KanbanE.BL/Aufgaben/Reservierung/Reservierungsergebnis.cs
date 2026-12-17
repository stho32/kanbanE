using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Reservierung;

public abstract record Reservierungsergebnis
{
    private Reservierungsergebnis() { }

    public sealed record Reserviert(Reservierungsbild Bild, Reservierungsart Art) : Reservierungsergebnis;
    public sealed record Vergeben : Reservierungsergebnis;
    public sealed record InstanzFehlt : Reservierungsergebnis;
    public sealed record NichtGefunden : Reservierungsergebnis;
    public sealed record OhneBearbeitungsrecht : Reservierungsergebnis;
}

public enum Reservierungsart
{
    Neu,
    Verlaengert,
    Uebernommen
}
