namespace KanbanE.BL.Boards.Ansicht;

public abstract record Kartenseitenergebnis
{
    public sealed record Gefunden(int BoardId, Kartenseitenform Form, Kartenseite Seite, long GelieferteZeilen) : Kartenseitenergebnis;
    public sealed record NichtGefunden : Kartenseitenergebnis;
    public sealed record FalscheLeseform(Leseformgrund Grund) : Kartenseitenergebnis;
}
