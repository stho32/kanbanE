namespace KanbanE.BL.Boards.Umbenennen;

public abstract record Umbenennergebnis
{
    private Umbenennergebnis() { }

    public sealed record Umbenannt(int BoardId, string Slug, string Titel) : Umbenennergebnis;
    public sealed record Unveraendert(string Slug, string Titel) : Umbenennergebnis;
    public sealed record TitelAbgewiesen(int BoardId, Titelgrund Grund) : Umbenennergebnis;
    public sealed record BoardUnbekannt : Umbenennergebnis;
    public sealed record KeinRecht(int BoardId) : Umbenennergebnis;
}
