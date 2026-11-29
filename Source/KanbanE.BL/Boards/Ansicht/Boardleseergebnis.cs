namespace KanbanE.BL.Boards.Ansicht;

public abstract record Boardleseergebnis
{
    public sealed record Gefunden(Boardsicht Sicht, Boardleseform Form, long GelieferteZeilen) : Boardleseergebnis;
    public sealed record NichtGefunden : Boardleseergebnis;
    public sealed record FalscheLeseform(Leseformgrund Grund) : Boardleseergebnis;
}
