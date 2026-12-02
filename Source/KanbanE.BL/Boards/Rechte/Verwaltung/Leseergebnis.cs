namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public abstract record Leseergebnis
{
    private Leseergebnis() { }

    public sealed record Liste(int BoardId, string Slug, Rechteliste Rechte) : Leseergebnis;
    public sealed record BoardUnbekannt : Leseergebnis;
    public sealed record NichtVerwaltet(int BoardId) : Leseergebnis;
}
