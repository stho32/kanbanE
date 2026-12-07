using KanbanE.BL.Benutzerverwaltung.Anmeldungen;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Tests.Benutzerverwaltung.Anmeldungen;

internal sealed class ZaehlendesAnmeldungsverzeichnis(Dictionary<int, Anmeldedaten> jePersonId, Dictionary<int, int>? geloeschteBenutzerIdJePersonId = null) : IAnmeldungsverzeichnis
{
    public int Lesezugriffe { get; private set; }

    public IReadOnlyCollection<int>? LetzteKennungen { get; private set; }

    public Task<Seitenanmeldungen> LiesAsync(IReadOnlyCollection<int> personIds, CancellationToken ct)
    {
        Lesezugriffe++;
        LetzteKennungen = personIds;
        return Task.FromResult(new Seitenanmeldungen(jePersonId, geloeschteBenutzerIdJePersonId ?? [], new Lesezaehlung(1, jePersonId.Count)));
    }
}
