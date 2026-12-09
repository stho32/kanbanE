using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Archivierung;

public sealed class Boardarchivierung(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly SqlZugriff _sql = new();
    private readonly BoardRepository _boards = new();
    private readonly BenutzeranzeigeRepository _benutzer = new(verbindung);
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly EreignisRepository _ereignisse = new();

    public async Task<Boardarchivergebnis> ArchiviereAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var (ergebnis, weckruf) = await AendereAsync(benutzer, slug, sollArchiviertSein: true, ct);
        if (weckruf is not null)
        {
            await verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    public async Task<Boardarchivergebnis> HoleZurueckAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var (ergebnis, _) = await AendereAsync(benutzer, slug, sollArchiviertSein: false, ct);
        return ergebnis;
    }

    private async Task<(Boardarchivergebnis Ergebnis, GeschriebenesEreignis? Weckruf)> AendereAsync(
        AngemeldeterBenutzer benutzer, string slug, bool sollArchiviertSein, CancellationToken ct)
    {
        if (benutzer.Zugang != Zugangsart.Sitzung)
        {
            return (new Boardarchivergebnis.SitzungErforderlich(), null);
        }

        var istAdressierbar = Boardslug.KannEinSlugSein(slug);
        if (!istAdressierbar)
        {
            return (new Boardarchivergebnis.BoardUnbekannt(), null);
        }

        return await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => AendereUnterSperreAsync(tx, benutzer, slug, sollArchiviertSein, ct), ct), ct);
    }

    private async Task<(Boardarchivergebnis, GeschriebenesEreignis?)> AendereUnterSperreAsync(
        SqlTransaktion tx, AngemeldeterBenutzer benutzer, string slug, bool sollArchiviertSein, CancellationToken ct)
    {
        var istAktiv = await _benutzer.SperreAktivenAsync(tx, benutzer.Id, ct);
        if (!istAktiv)
        {
            return (new Boardarchivergebnis.SitzungUngueltig(), null);
        }

        var stand = await _boards.SperreFuerArchivierungAsync(tx, slug, ct);
        if (stand is null || stand.IstGeloescht)
        {
            return (new Boardarchivergebnis.BoardUnbekannt(), null);
        }

        var stufe = await _rechte.LiesWirksameStufeAsync(tx, benutzer, stand.Id, ct);
        return await AendereVerwaltetesBoardAsync(tx, benutzer, stand, stufe, sollArchiviertSein, ct);
    }

    private async Task<(Boardarchivergebnis, GeschriebenesEreignis?)> AendereVerwaltetesBoardAsync(SqlTransaktion tx,
        AngemeldeterBenutzer benutzer, Boardarchivstand stand, Boardstufe? stufe, bool sollArchiviertSein, CancellationToken ct)
    {
        var istArchiviert = stand.ArchiviertAm.HasValue;
        var darfVerwalten = stufe == Boardstufe.Administrator;
        var istVerborgen = stufe is null || (istArchiviert && !darfVerwalten);
        if (istVerborgen)
        {
            return (new Boardarchivergebnis.BoardUnbekannt(), null);
        }

        if (!darfVerwalten)
        {
            return (new Boardarchivergebnis.KeinRecht(stand.Id), null);
        }

        if (istArchiviert == sollArchiviertSein)
        {
            return (new Boardarchivergebnis.Unveraendert(stand.Slug, stand.Titel, stand.ArchiviertAm), null);
        }

        var jetzt = uhr.GetUtcNow();
        if (sollArchiviertSein)
        {
            await _boards.ArchivierungSetzenAsync(tx, stand.Id, benutzer.Id, jetzt, ct);
            var ereignis = await _ereignisse.BoardArchiviertAnhaengenAsync(tx, stand.Id, benutzer, jetzt, ct);
            return (new Boardarchivergebnis.Archiviert(stand.Id, stand.Slug, stand.Titel, jetzt), ereignis);
        }

        await _boards.ArchivierungAufhebenAsync(tx, stand.Id, benutzer.Id, jetzt, ct);
        await _ereignisse.BoardZurueckgeholtAnhaengenAsync(tx, stand.Id, benutzer, jetzt, ct);
        return (new Boardarchivergebnis.Zurueckgeholt(stand.Id, stand.Slug, stand.Titel), null);
    }
}
