using System.Collections.ObjectModel;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed record Loeschantwort(string Kuerzel, ReadOnlyCollection<Loeschantwort.VerwaistesBoard> VerwaisteBoards)
{
    public sealed record VerwaistesBoard(string Slug, string Titel);
}
