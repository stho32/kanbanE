namespace KanbanE.BL.Ereignisse;

public sealed record GeschriebenesEreignis(long Nr, int BoardId, string Art, DateTimeOffset Zeitpunkt);
