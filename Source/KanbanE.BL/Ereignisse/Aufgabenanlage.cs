namespace KanbanE.BL.Ereignisse;

internal sealed record Aufgabenanlage(Guid AufgabeId, int BoardId, int SpalteId, int BenutzerId, int? PersonId, string Titel, IReadOnlyList<string> Zustaendige,
    DateTimeOffset Zeitpunkt);
