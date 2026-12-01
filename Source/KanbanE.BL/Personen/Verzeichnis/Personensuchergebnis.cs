namespace KanbanE.BL.Personen.Verzeichnis;

public abstract record Personensuchergebnis
{
    public sealed record Gesucht(Personensuchzeilen Treffer, bool Mehr) : Personensuchergebnis;
    public sealed record Abgewiesen : Personensuchergebnis;
}
