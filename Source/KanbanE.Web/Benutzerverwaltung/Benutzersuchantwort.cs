using System.Collections.ObjectModel;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed record Benutzersuchantwort(ReadOnlyCollection<Benutzersuchantwort.Suchtreffer> Treffer, bool Mehr)
{
    public sealed record Suchtreffer(string Kuerzel, string Name);
}
