namespace KanbanE.BL.Boards;

public abstract record Boardanlageergebnis
{
    public sealed record Angelegt(Board Board) : Boardanlageergebnis;
    public sealed record TitelAbgewiesen(Titelgrund Grund) : Boardanlageergebnis;
    public sealed record SlugVergeben(string Slug) : Boardanlageergebnis;
}
