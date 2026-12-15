using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public sealed class RechtEntziehen
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Verwaltungshaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte;
    private readonly Rechtelageleser _lage;
    private readonly EreignisRepository _ereignisse = new();

    public RechtEntziehen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Verwaltungshaken.Keine)
    {
    }

    internal RechtEntziehen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Verwaltungshaken haken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _rechte = new RechteRepository(verbindung);
        _lage = new Rechtelageleser(_rechte, new BenutzeranzeigeRepository(verbindung));
    }

    public async Task<Entzugsergebnis> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string slug, string kuerzel, CancellationToken ct)
    {
        Boardeinstellungszugang.VerlangeDarfEinrichten(aufrufer);
        var board = await _rechte.FindeSichtbaresAsync(aufrufer, slug, ct);
        if (board is null)
        {
            return new Entzugsergebnis.BoardUnbekannt();
        }

        var verwaltetDasBoard = RechteRepository.Darf(aufrufer, board, Boardstufe.Administrator);
        if (!verwaltetDasBoard)
        {
            return new Entzugsergebnis.NichtVerwaltet(board.Id);
        }

        var hatKuerzelform = Kuerzelregel.IstGueltig(kuerzel);
        if (!hatKuerzelform)
        {
            return new Entzugsergebnis.ZielUnbekannt(board.Id);
        }

        await _haken.NachDerVorpruefung();
        var ausgang = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => EntzieheUnterSperreAsync(tx, aufrufer, board.Id, kuerzel, ct), ct), ct);
        if (ausgang.Meldung is not null)
        {
            await _verteiler.MeldenAsync(ausgang.Meldung);
        }

        return ausgang.Ergebnis;
    }

    private async Task<Entzugsausgang> EntzieheUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, int boardId,
        string kuerzel, CancellationToken ct)
    {
        var lage = await _lage.SperreUndLiesAsync(tx, aufrufer, boardId, kuerzel, zielSperren: false, ct);
        var entscheidung = Rechteregel.EntscheideEntziehen(lage);
        return entscheidung switch
        {
            Rechteentscheidung.BoardUnbekannt => OhneMeldung(new Entzugsergebnis.BoardUnbekannt()),
            Rechteentscheidung.KeinRecht => OhneMeldung(new Entzugsergebnis.NichtVerwaltet(boardId)),
            Rechteentscheidung.ZielUnbekannt => OhneMeldung(new Entzugsergebnis.ZielUnbekannt(boardId)),
            Rechteentscheidung.Superadmin => OhneMeldung(new Entzugsergebnis.ZielSuperadmin(boardId)),
            Rechteentscheidung.LetzterAdministrator => OhneMeldung(new Entzugsergebnis.LetzterAdministrator(boardId)),
            Rechteentscheidung.Unveraendert => OhneMeldung(new Entzugsergebnis.NichtVorhanden(boardId)),
            Rechteentscheidung.Entziehen => await LoescheAsync(tx, aufrufer, boardId, lage.Ziel!, lage.ZeileDesZiels!, ct),
            _ => throw new InvalidOperationException($"Unerwartete Entscheidung beim Entziehen: {entscheidung}.")
        };
    }

    private static Entzugsausgang OhneMeldung(Entzugsergebnis ergebnis) => new(ergebnis, null);

    private async Task<Entzugsausgang> LoescheAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, int boardId, Zielbenutzer ziel,
        Rechtzeile zeile, CancellationToken ct)
    {
        await _rechte.LoescheAsync(tx, boardId, ziel.Id, ct);
        await _haken.NachDemSchreiben();
        var aenderung = new Rechtsaenderung("recht.entzogen", boardId, ziel.Id, Stufenregel.Wort(zeile.Stufe), null, aufrufer.Id,
            aufrufer.EigenePersonId, _uhr.GetUtcNow());
        var meldung = await _ereignisse.RechtsaenderungAnhaengenAsync(tx, aenderung, ct);
        return new Entzugsausgang(new Entzugsergebnis.Entzogen(boardId, ziel.Id, zeile.Stufe), meldung);
    }

    private sealed record Entzugsausgang(Entzugsergebnis Ergebnis, GeschriebenesEreignis? Meldung);
}
