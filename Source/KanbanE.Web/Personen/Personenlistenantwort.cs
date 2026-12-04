using System.Collections.ObjectModel;

namespace KanbanE.Web.Personen;

internal sealed record Personenlistenantwort(ReadOnlyCollection<Personenlistenantwort.Eintrag> Eintraege, int Seite, int ProSeite, int Gesamt)
{
    public sealed record Eintrag(string Kuerzel, string Name, string Art, bool MitBenutzer, string Zustand);
}
