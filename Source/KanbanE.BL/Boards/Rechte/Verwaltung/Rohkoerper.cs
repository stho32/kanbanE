namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Was der Host vom Körper einer Anfrage liefert: die Bytes oder den Grund, warum er sie nicht gelesen hat (415, 413, 400, 408).
public abstract record Rohkoerper
{
    private Rohkoerper() { }

    public sealed record KoerperGelesen(byte[] Bytes) : Rohkoerper;
    public sealed record KoerperAbgewiesen(string Code) : Rohkoerper;
}
