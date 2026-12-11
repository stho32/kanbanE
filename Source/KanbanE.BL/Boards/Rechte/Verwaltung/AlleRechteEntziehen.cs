using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Baustein mit der Transaktion des Aufrufers (Benutzer löschen, später Umwandeln): entzieht jedes Boardrecht eines Benutzers,
// je Board ein Ereignis. Die Regel „letzter Administrator“ gilt hier bewusst nicht — das Board wird verwaist gemeldet.
// Sperrfolge Benutzer vor Board vor BoardRecht: die Benutzerzeile sperrt der Aufrufer.
internal sealed class AlleRechteEntziehen
{
    private readonly EreignisRepository _ereignisse = new();

    public async Task<Rechteentzug> EntziehenAsync(SqlTransaktion tx, int benutzerId, AngemeldeterBenutzer handelnder, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        await RechteRepository.SperreBoardsMitRechtAsync(tx, benutzerId, ct);
        var entzogen = await RechteRepository.LoescheAlleAsync(tx, benutzerId, ct);
        if (entzogen.Count == 0)
        {
            return new Rechteentzug(0, VerwaisteBoards.Keine, []);
        }

        var aenderungen = entzogen.Select(recht => new Rechtsaenderung("recht.entzogen", recht.BoardId, benutzerId, Stufenregel.Wort(recht.Stufe),
            null, handelnder.Id, handelnder.EigenePersonId, jetzt)).ToList();
        var meldungen = await _ereignisse.RechtsaenderungenAnhaengenAsync(tx, aenderungen, ct);
        // Verwaist „durch dieses Entziehen“ kann nur ein Board werden, auf dem er Administrator war (R00037, Kriterium „Liste“).
        var warAdministrator = entzogen.Where(recht => recht.Stufe == Boardstufe.Administrator).Select(recht => recht.BoardId).ToList();
        var verwaiste = await RechteRepository.LiesOhneAdministratorAsync(tx, warAdministrator, ct);
        return new Rechteentzug(entzogen.Count, verwaiste, meldungen);
    }
}
