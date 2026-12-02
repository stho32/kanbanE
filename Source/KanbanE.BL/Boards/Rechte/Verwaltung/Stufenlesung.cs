namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public abstract record Stufenlesung
{
    private Stufenlesung() { }

    public sealed record StufeGelesen(Boardstufe Stufe) : Stufenlesung;
    public sealed record StufeAbgewiesen(string Code) : Stufenlesung;
}
