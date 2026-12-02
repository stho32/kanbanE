namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public abstract record Rechtergebnis
{
    private Rechtergebnis() { }

    public sealed record RechtGesetzt(int BoardId, Rechteintrag Eintrag, Boardstufe? Vorher, bool WurdeGeaendert) : Rechtergebnis;
    public sealed record BoardUnbekannt : Rechtergebnis;
    public sealed record NichtVerwaltet(int BoardId) : Rechtergebnis;
    public sealed record KoerperUngueltig(int BoardId, string Code) : Rechtergebnis;
    public sealed record ZielUnbekannt(int BoardId) : Rechtergebnis;
    public sealed record ZielSuperadmin(int BoardId) : Rechtergebnis;
    public sealed record LetzterAdministrator(int BoardId) : Rechtergebnis;
}
