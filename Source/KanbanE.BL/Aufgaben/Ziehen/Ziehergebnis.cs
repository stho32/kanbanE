using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Jede Abweisung nennt das Board nur, wenn der Aufrufer es sieht (Angriffsmatrix F5): `OhneSichtbaresBoard` nennt nie eine Kennung.
public abstract record Ziehergebnis
{
    private Ziehergebnis() { }

    public sealed record Gezogen(int BoardId, Guid Aufgabe, Ziehspalte Von, Ziehspalte Nach, Reservierungsbild Reservierung, Reservierungsart Art, int Kandidaten) : Ziehergebnis;
    public sealed record NichtsFrei(int BoardId, int VonSpalteId, int Kandidaten) : Ziehergebnis;
    public sealed record OhneSichtbaresBoard : Ziehergebnis;
    public sealed record OhneBearbeitungsrecht(int BoardId) : Ziehergebnis;
    public sealed record InstanzFehlt(int BoardId) : Ziehergebnis;
    public sealed record UngueltigeSpalte(int BoardId) : Ziehergebnis;
    public sealed record KeineFolgespalte(int BoardId, int VonSpalteId) : Ziehergebnis;
    public sealed record DurchRegelAbgewiesen(int BoardId, int Status, string Code) : Ziehergebnis;
}

public sealed record Ziehspalte(int Id, string Name);
