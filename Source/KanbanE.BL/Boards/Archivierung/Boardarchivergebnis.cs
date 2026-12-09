namespace KanbanE.BL.Boards.Archivierung;

public abstract record Boardarchivergebnis
{
    public sealed record Archiviert(int BoardId, string Slug, string Titel, DateTimeOffset ArchiviertAm) : Boardarchivergebnis;
    public sealed record Zurueckgeholt(int BoardId, string Slug, string Titel) : Boardarchivergebnis;
    public sealed record Unveraendert(string Slug, string Titel, DateTimeOffset? ArchiviertAm) : Boardarchivergebnis;
    public sealed record KeinRecht(int BoardId) : Boardarchivergebnis;
    public sealed record BoardUnbekannt : Boardarchivergebnis;
    public sealed record SitzungErforderlich : Boardarchivergebnis;
    public sealed record SitzungUngueltig : Boardarchivergebnis;
}
