namespace KanbanE.BL.Ereignisse;

public sealed record GeschriebenesEreignis(long Nr, int BoardId, string Art, DateTimeOffset Zeitpunkt, Guid? AufgabeId = null,
    int? SpalteId = null, int? VonSpalteId = null);
