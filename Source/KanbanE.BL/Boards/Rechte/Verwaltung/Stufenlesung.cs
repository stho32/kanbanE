namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public abstract record Stufenlesung
{
    private Stufenlesung() { }

    public sealed record Gelesen(Boardstufe Stufe) : Stufenlesung;
    public sealed record Abgewiesen(string Code) : Stufenlesung;
}
