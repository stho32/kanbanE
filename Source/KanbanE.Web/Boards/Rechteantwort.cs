using System.Collections.ObjectModel;

namespace KanbanE.Web.Boards;

internal sealed record Rechtelistenantwort(string Board, ReadOnlyCollection<Rechtelistenantwort.Recht> Rechte)
{
    public sealed record Recht(string Kuerzel, string Name, string Stufe, DateTimeOffset Seit, bool Ich);
}

internal sealed record Rechtantwort(string Kuerzel, string Name, string Stufe, DateTimeOffset Seit, string? Vorher);
