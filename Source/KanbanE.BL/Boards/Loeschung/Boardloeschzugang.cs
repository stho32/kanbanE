using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Loeschung;

internal sealed class Boardloeschzugang(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly BoardRepository _boards = new();
    private readonly BenutzeranzeigeRepository _benutzer = new(verbindung);
    private readonly RechteRepository _rechte = new(verbindung);

    internal async Task<Boardloeschergebnis> UnterVerwaltungssperreAsync(AngemeldeterBenutzer benutzer, string slug,
        Func<SqlTransaktion, Boardarchivstand, Task<Boardloeschergebnis>> wennVerwaltet, CancellationToken ct)
    {
        var hatSitzung = benutzer.Zugang == Zugangsart.Sitzung;
        if (!hatSitzung)
        {
            return new Boardloeschergebnis.SitzungErforderlich();
        }

        var istAdressierbar = Boardslug.KannEinSlugSein(slug);
        if (!istAdressierbar)
        {
            return new Boardloeschergebnis.BoardUnbekannt();
        }

        return await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => PruefeUnterSperreAsync(tx, benutzer, slug, wennVerwaltet, ct), ct), ct);
    }

    private async Task<Boardloeschergebnis> PruefeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, string slug,
        Func<SqlTransaktion, Boardarchivstand, Task<Boardloeschergebnis>> wennVerwaltet, CancellationToken ct)
    {
        var istAktiv = await _benutzer.SperreAktivenAsync(tx, benutzer.Id, ct);
        if (!istAktiv)
        {
            return new Boardloeschergebnis.SitzungUngueltig();
        }

        var board = await _boards.SperreFuerArchivierungAsync(tx, slug, ct);
        var istUnbekannt = board is null || board.IstGeloescht;
        if (istUnbekannt)
        {
            return new Boardloeschergebnis.BoardUnbekannt();
        }

        return await PruefeVerwaltungAsync(tx, benutzer, board!, wennVerwaltet, ct);
    }

    private async Task<Boardloeschergebnis> PruefeVerwaltungAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Boardarchivstand board,
        Func<SqlTransaktion, Boardarchivstand, Task<Boardloeschergebnis>> wennVerwaltet, CancellationToken ct)
    {
        var stufe = await _rechte.LiesWirksameStufeAsync(tx, benutzer, board.Id, ct);
        var darfVerwalten = stufe == Boardstufe.Administrator;
        var istVerborgen = stufe is null || (board.ArchiviertAm.HasValue && !darfVerwalten);
        if (istVerborgen)
        {
            return new Boardloeschergebnis.BoardUnbekannt();
        }

        if (!darfVerwalten)
        {
            return new Boardloeschergebnis.KeinRecht();
        }

        return await wennVerwaltet(tx, board);
    }
}
