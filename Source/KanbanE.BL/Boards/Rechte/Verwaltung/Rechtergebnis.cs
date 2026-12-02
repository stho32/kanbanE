namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public abstract record Rechtergebnis
{
    private Rechtergebnis() { }

    public sealed record Gesetzt(int BoardId, Rechteintrag Eintrag, Boardstufe? Vorher, bool WurdeGeaendert) : Rechtergebnis;
    public sealed record BoardUnbekannt : Rechtergebnis;
    public sealed record KeinRecht(int BoardId) : Rechtergebnis;
    public sealed record Ungueltig(int BoardId, string Code) : Rechtergebnis;
    public sealed record ZielUnbekannt(int BoardId) : Rechtergebnis;
    public sealed record Superadmin(int BoardId) : Rechtergebnis;
    public sealed record LetzterAdministrator(int BoardId) : Rechtergebnis;
}
