namespace KanbanE.BL.Boards.Nutzung;

public abstract record Merkergebnis
{
    public sealed record Gemerkt : Merkergebnis;
    public sealed record BoardNichtSichtbar : Merkergebnis;
}
