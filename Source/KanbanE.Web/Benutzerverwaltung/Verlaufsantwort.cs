using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Benutzerverwaltung.Verlauf;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed record Verlaufsantwort(ReadOnlyCollection<Verlaufsantwort.Eintrag> Eintraege)
{
    public sealed record Eintrag(DateTimeOffset Zeitpunkt, string Art, Person? Durch, ReadOnlyDictionary<string, long> Zusatz,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Kuerzelwechsel? Kuerzel = null)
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

            Kuerzelwechsel? kuerzel = null;
            if (eintrag.Kuerzel is not null)
            {
                kuerzel = new Kuerzelwechsel(eintrag.Kuerzel.Alt, eintrag.Kuerzel.Neu);
            }

            return new Eintrag(eintrag.Zeitpunkt, eintrag.Art, durch, zusatz.AsReadOnly(), kuerzel);
        }
    }

    public sealed record Person(string Kuerzel, string Name);

    public sealed record Kuerzelwechsel(string Alt, string Neu);
}
