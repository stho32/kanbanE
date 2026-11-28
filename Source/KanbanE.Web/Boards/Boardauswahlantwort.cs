using System.Collections.ObjectModel;

namespace KanbanE.Web.Boards;

internal sealed record Boardauswahlantwort(ReadOnlyCollection<Boardauswahlantwort.Eintrag> Boards, bool Weiter)
{
    public sealed record Eintrag(string Slug, string Titel);
}
