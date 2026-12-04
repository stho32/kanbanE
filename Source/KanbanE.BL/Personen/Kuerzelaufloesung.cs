namespace KanbanE.BL.Personen;

internal sealed record Kuerzelaufloesung(IReadOnlyList<int> PersonIds, IReadOnlyList<string> Unbekannte, IReadOnlyList<string> Stillgelegte);
