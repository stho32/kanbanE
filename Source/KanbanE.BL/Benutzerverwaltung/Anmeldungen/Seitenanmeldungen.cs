using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

// Je PersonId höchstens eine Anmeldedaten; Personen ohne Benutzer fehlen. Die Kennung des Benutzers (`dbo.Benutzer.Id`) bleibt hier: sie führt die
// Gelöschten der Seite zu ihren verwaisten Boards und gelangt nie in die Antwort (Angriffsmatrix I0233 O16).
public sealed class Seitenanmeldungen(IReadOnlyDictionary<int, Anmeldedaten> jePersonId, IReadOnlyDictionary<int, int> geloeschteBenutzerIdJePersonId,
    Lesezaehlung lesezaehlung)
{
    public Lesezaehlung Lesezaehlung { get; } = lesezaehlung;

    public int Anzahl => jePersonId.Count;

    // Nur die Benutzer, deren Anmeldung in derselben Abfrage als gelöscht gelesen wurde.
    public IReadOnlyCollection<int> GeloeschteBenutzerIds => geloeschteBenutzerIdJePersonId.Values.ToArray();

    public Anmeldedaten? Von(int personId)
    {
        var gefunden = jePersonId.TryGetValue(personId, out var anmeldung);
        if (!gefunden)
        {
            return null;
        }

        return anmeldung;
    }

    public int? GeloeschteBenutzerIdVon(int personId)
    {
        var gefunden = geloeschteBenutzerIdJePersonId.TryGetValue(personId, out var benutzerId);
        if (!gefunden)
        {
            return null;
        }

        return benutzerId;
    }
}
