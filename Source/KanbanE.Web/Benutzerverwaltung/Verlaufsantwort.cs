using System.Collections.ObjectModel;
using KanbanE.BL.Benutzerverwaltung.Verlauf;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed record Verlaufsantwort(ReadOnlyCollection<Verlaufsantwort.Eintrag> Eintraege)
{
    public sealed record Eintrag(DateTimeOffset Zeitpunkt, string Art, Person? Durch, ReadOnlyDictionary<string, long> Zusatz)
    {
        public static Eintrag Aus(Verlaufseintrag eintrag)
        {
            Person? durch = null;
            if (eintrag.Durch is not null)
            {
                durch = new Person(eintrag.Durch.Kuerzel, eintrag.Durch.Name);
            }

            var zusatz = new Dictionary<string, long>();
            foreach (var zahl in eintrag.Zusatz)
            {
                zusatz[zahl.Key] = zahl.Value;
            }

            return new Eintrag(eintrag.Zeitpunkt, eintrag.Art, durch, zusatz.AsReadOnly());
        }
    }

    public sealed record Person(string Kuerzel, string Name);
}
