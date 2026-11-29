namespace KanbanE.BL.Boards.Ansicht;

public abstract record Boardauswahlergebnis
{
    public sealed record Gefunden(Boardauswahl Auswahl, Boardauswahlform Form, long GelieferteZeilen) : Boardauswahlergebnis;
    public sealed record FalscheLeseform(Leseformgrund Grund) : Boardauswahlergebnis;
}
