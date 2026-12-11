namespace KanbanE.BL.Boards.Info;

public sealed record Infostand(string Text, int Version, DateTimeOffset? GeaendertAm, Infobearbeiter? GeaendertVon, Infobearbeiter? Ueber = null)
{
    internal static Infostand Leer { get; } = new("", 0, null, null);
}
