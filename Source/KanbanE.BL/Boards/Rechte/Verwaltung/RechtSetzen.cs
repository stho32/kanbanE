using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public sealed class RechtSetzen
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Verwaltungshaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte;
    private readonly Rechtelageleser _lage;
    private readonly EreignisRepository _ereignisse = new();

    public RechtSetzen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Verwaltungshaken.Keine)
    {
    }

    internal RechtSetzen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Verwaltungshaken haken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _rechte = new RechteRepository(verbindung);
        _lage = new Rechtelageleser(_rechte, new BenutzeranzeigeRepository(verbindung));
    }

    // Wer das Board nicht verwaltet, erfährt nichts über Körper oder Ziel: der Körper wird erst nach der Rechteprüfung gelesen.
    public async Task<Rechtergebnis> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string slug, string kuerzel,
        Func<CancellationToken, Task<Rohkoerper>> liesKoerper, CancellationToken ct)
    {
        Boardeinstellungszugang.VerlangeDarfEinrichten(aufrufer);
        var board = await _rechte.FindeSichtbaresAsync(aufrufer, slug, ct);
        if (board is null)
        {
            return new Rechtergebnis.BoardUnbekannt();
        }

        var verwaltetDasBoard = RechteRepository.Darf(aufrufer, board, Boardstufe.Administrator);
        if (!verwaltetDasBoard)
        {
            return new Rechtergebnis.NichtVerwaltet(board.Id);
        }

        var stufe = LiesStufe(await liesKoerper(ct));
        if (stufe is Stufenlesung.StufeAbgewiesen abgewiesen)
        {
            return new Rechtergebnis.KoerperUngueltig(board.Id, abgewiesen.Code);
        }

        var hatKuerzelform = Kuerzelregel.IstGueltig(kuerzel);
        if (!hatKuerzelform)
        {
            return new Rechtergebnis.ZielUnbekannt(board.Id);
        }

        await _haken.NachDerVorpruefung();
        var gewuenscht = ((Stufenlesung.StufeGelesen)stufe).Stufe;
        var ausgang = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => SetzeUnterSperreAsync(tx, aufrufer, board.Id, kuerzel, gewuenscht, ct), ct), ct);
        if (ausgang.Meldung is not null)
        {
            await _verteiler.MeldenAsync(ausgang.Meldung);
        }

        return ausgang.Ergebnis;
    }

    private static Stufenlesung LiesStufe(Rohkoerper koerper) => koerper switch
    {
        Rohkoerper.KoerperGelesen gelesen => Stufeneingabe.Lies(gelesen.Bytes),
        Rohkoerper.KoerperAbgewiesen abgewiesen => new Stufenlesung.StufeAbgewiesen(abgewiesen.Code),
        _ => throw new InvalidOperationException("Unbekannte Form des Körpers.")
    };

    private async Task<Setzausgang> SetzeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, int boardId, string kuerzel,
        Boardstufe gewuenscht, CancellationToken ct)
    {
        var lage = await _lage.SperreUndLiesAsync(tx, aufrufer, boardId, kuerzel, zielSperren: true, ct);
        var entscheidung = Rechteregel.EntscheideSetzen(lage, gewuenscht);
        return entscheidung switch
        {
            Rechteentscheidung.BoardUnbekannt => OhneMeldung(new Rechtergebnis.BoardUnbekannt()),
            Rechteentscheidung.KeinRecht => OhneMeldung(new Rechtergebnis.NichtVerwaltet(boardId)),
            Rechteentscheidung.ZielUnbekannt => OhneMeldung(new Rechtergebnis.ZielUnbekannt(boardId)),
            Rechteentscheidung.Superadmin => OhneMeldung(new Rechtergebnis.ZielSuperadmin(boardId)),
            Rechteentscheidung.LetzterAdministrator => OhneMeldung(new Rechtergebnis.LetzterAdministrator(boardId)),
            Rechteentscheidung.Unveraendert => OhneMeldung(BleibtUnveraendert(aufrufer, boardId, lage)),
            Rechteentscheidung.Vergeben or Rechteentscheidung.Aendern => await SchreibeAsync(tx, aufrufer, boardId, lage, gewuenscht, ct),
            _ => throw new InvalidOperationException($"Unerwartete Entscheidung beim Setzen: {entscheidung}.")
        };
    }

    private static Setzausgang OhneMeldung(Rechtergebnis ergebnis) => new(ergebnis, null);

    private static Rechtergebnis.RechtGesetzt BleibtUnveraendert(AngemeldeterBenutzer aufrufer, int boardId, Rechtelage lage)
    {
        var zeile = lage.ZeileDesZiels!;
        var eintrag = Eintrag(aufrufer, lage.Ziel!, zeile.Stufe, zeile.Seit);
        return new Rechtergebnis.RechtGesetzt(boardId, eintrag, zeile.Stufe, WurdeGeaendert: false);
    }

    private async Task<Setzausgang> SchreibeAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, int boardId, Rechtelage lage,
        Boardstufe gewuenscht, CancellationToken ct)
    {
        var ziel = lage.Ziel!;
        var vorher = lage.ZeileDesZiels?.Stufe;
        var jetzt = _uhr.GetUtcNow();
        var art = "recht.geaendert";
        if (vorher is null)
        {
            art = "recht.gewaehrt";
            await _rechte.FuegeEinAsync(tx, boardId, ziel.Id, gewuenscht, jetzt, ct);
        }
        else
        {
            await _rechte.AendereAsync(tx, boardId, ziel.Id, gewuenscht, jetzt, ct);
        }

        await _haken.NachDemSchreiben();
        var aenderung = new Rechtsaenderung(art, boardId, ziel.Id, WortOderNichts(vorher), Stufenregel.Wort(gewuenscht), aufrufer.Id,
            aufrufer.EigenePersonId, jetzt);
        var meldung = await _ereignisse.RechtsaenderungAnhaengenAsync(tx, aenderung, ct);
        var ergebnis = new Rechtergebnis.RechtGesetzt(boardId, Eintrag(aufrufer, ziel, gewuenscht, jetzt), vorher, WurdeGeaendert: true);
        return new Setzausgang(ergebnis, meldung);
    }

    private static string? WortOderNichts(Boardstufe? stufe)
    {
        if (stufe is Boardstufe bekannt)
        {
            return Stufenregel.Wort(bekannt);
        }

        return null;
    }

    private static Rechteintrag Eintrag(AngemeldeterBenutzer aufrufer, Zielbenutzer ziel, Boardstufe stufe, DateTimeOffset seit) =>
        new(ziel.Id, ziel.Kuerzel, ziel.Name, stufe, seit, ziel.Id == aufrufer.Id);

    private sealed record Setzausgang(Rechtergebnis Ergebnis, GeschriebenesEreignis? Meldung);
}
