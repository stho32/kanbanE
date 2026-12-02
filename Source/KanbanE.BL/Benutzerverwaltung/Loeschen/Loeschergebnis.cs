using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.Benutzerverwaltung.Loeschen;

public abstract record Loeschergebnis
{
    public sealed record Geloescht(string Kuerzel, VerwaisteBoards VerwaisteBoards) : Loeschergebnis;
    public sealed record OhneVerwaltungsrecht : Loeschergebnis;
    public sealed record Unbekannt : Loeschergebnis;
    public sealed record SuperadminNichtLoeschbar : Loeschergebnis;
    public sealed record BereitsGeloescht : Loeschergebnis;
}
