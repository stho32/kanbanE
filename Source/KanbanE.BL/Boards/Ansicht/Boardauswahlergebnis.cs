namespace KanbanE.BL.Boards.Ansicht;

public abstract record Boardauswahlergebnis
{
    public sealed record Gefunden(Boardauswahl Auswahl, Boardauswahlform Form, long GelieferteZeilen, int? Archivierte = null) : Boardauswahlergebnis;
    public sealed record FalscheLeseform(Leseformgrund Grund) : Boardauswahlergebnis;
}
