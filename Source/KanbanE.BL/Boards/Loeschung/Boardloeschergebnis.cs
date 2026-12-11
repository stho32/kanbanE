namespace KanbanE.BL.Boards.Loeschung;

public abstract record Boardloeschergebnis
{
    private Boardloeschergebnis() { }

    public sealed record Geloescht(int BoardId, string Slug, string Titel, Loeschfolgen Folgen) : Boardloeschergebnis;
    public sealed record FolgenGelesen(Loeschfolgen Folgen) : Boardloeschergebnis;
    public sealed record SitzungErforderlich : Boardloeschergebnis;
    public sealed record SitzungUngueltig : Boardloeschergebnis;
    public sealed record BoardUnbekannt : Boardloeschergebnis;
    public sealed record KeinRecht : Boardloeschergebnis;
}
