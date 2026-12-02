namespace KanbanE.BL.Boards;

public abstract record Boardanlageergebnis
{
    public sealed record Angelegt(Board Board) : Boardanlageergebnis;
    public sealed record TitelAbgewiesen(Titelgrund Grund) : Boardanlageergebnis;
    public sealed record SlugVergeben(string Slug) : Boardanlageergebnis;

    // Der Anleger wurde gelöscht, während seine Anfrage lief (ADR-0043): sein Zugang endet wie bei jeder anderen Anfrage.
    public sealed record OhneZugang : Boardanlageergebnis;
}
