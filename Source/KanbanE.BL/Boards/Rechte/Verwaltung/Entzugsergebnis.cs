namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public abstract record Entzugsergebnis
{
    private Entzugsergebnis() { }

    public sealed record Entzogen(int BoardId, int BenutzerId, Boardstufe Stufe) : Entzugsergebnis;
    public sealed record NichtVorhanden(int BoardId) : Entzugsergebnis;
    public sealed record BoardUnbekannt : Entzugsergebnis;
    public sealed record KeinRecht(int BoardId) : Entzugsergebnis;
    public sealed record ZielUnbekannt(int BoardId) : Entzugsergebnis;
    public sealed record Superadmin(int BoardId) : Entzugsergebnis;
    public sealed record LetzterAdministrator(int BoardId) : Entzugsergebnis;
}
