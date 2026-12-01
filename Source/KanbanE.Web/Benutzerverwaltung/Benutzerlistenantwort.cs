using System.Collections.ObjectModel;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed record Benutzerlistenantwort(ReadOnlyCollection<Benutzerlistenantwort.Eintrag> Eintraege, int Seite, int ProSeite, int Gesamt)
{
    public sealed record Eintrag(string Kuerzel, string Name, string Anmeldename, string Zustand, DateTimeOffset AngelegtAm);
}
