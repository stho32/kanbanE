using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

// Je PersonId höchstens eine Anmeldedaten; Personen ohne Benutzer fehlen.
public sealed class Seitenanmeldungen(IReadOnlyDictionary<int, Anmeldedaten> jePersonId, Lesezaehlung lesezaehlung)
{
    public Lesezaehlung Lesezaehlung { get; } = lesezaehlung;

    public int Anzahl => jePersonId.Count;

    public Anmeldedaten? Von(int personId)
    {
        var gefunden = jePersonId.TryGetValue(personId, out var anmeldung);
        if (!gefunden)
        {
            return null;
        }

        return anmeldung;
    }
}
