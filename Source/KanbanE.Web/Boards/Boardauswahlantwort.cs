using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace KanbanE.Web.Boards;

internal sealed record Boardauswahlantwort(ReadOnlyCollection<Boardauswahlantwort.Eintrag> Boards, bool Weiter,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Archivierte)
{
    public sealed record Eintrag(string Slug, string Titel);
}
