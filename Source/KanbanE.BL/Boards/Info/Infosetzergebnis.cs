namespace KanbanE.BL.Boards.Info;

public abstract record Infosetzergebnis
{
    private Infosetzergebnis() { }

    public sealed record Gesetzt(int BoardId, int Laenge, Infostand Stand) : Infosetzergebnis;
    public sealed record Unveraendert(Infostand Stand) : Infosetzergebnis;
    public sealed record InfoformUngueltig(string Grund) : Infosetzergebnis;
    public sealed record InfoBoardNichtSichtbar : Infosetzergebnis;
    public sealed record InfoSchreibenNichtErlaubt(int BoardId) : Infosetzergebnis;
    public sealed record ZuSchnell(int BoardId) : Infosetzergebnis;
    public sealed record Veraltet(int BoardId) : Infosetzergebnis;
}
