namespace KanbanE.BL.Boards.Nutzung;

public abstract record Merkergebnis
{
    public sealed record Gemerkt(int BoardId) : Merkergebnis;
    public sealed record BoardNichtSichtbar : Merkergebnis;
}
