namespace KanbanE.BL.Aufgaben.Commits;

public abstract record Commitlesung
{
    private Commitlesung() { }

    public sealed record Gelesen(IReadOnlyList<Commitverweis> Verweise) : Commitlesung;
    public sealed record AnfrageUngueltig : Commitlesung;
    public sealed record CommitsUngueltig : Commitlesung;
    public sealed record ZuViele : Commitlesung;
}
