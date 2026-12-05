using System.Collections.ObjectModel;

namespace KanbanE.Web.Personen;

internal sealed record Personensuchantwort(ReadOnlyCollection<Personensuchantwort.Suchtreffer> Treffer, bool Mehr)
{
    public sealed record Suchtreffer(string Kuerzel, string Name, string Art, bool MitBenutzer);
}
