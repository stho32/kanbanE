using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boardklassen;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Info;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Transkripterfassung;

namespace KanbanE.BL.Boardkopie;

public sealed class BoardDuplizieren(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly SqlZugriff _sql = new();
    private readonly BenutzeranzeigeRepository _benutzer = new(verbindung);
    private readonly BoardRepository _boards = new();
    private readonly NummernkreisRepository _kreise = new();
    private readonly BoardInfoRepository _info = new(verbindung);
    private readonly TranskripterfassungRepository _transkripte = new(verbindung);
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BoardKlassenRepository _klassen = new();
    private readonly Boards.Berichtsbasis.BoardBerichtsbasisRepository _berichtsbasis = new();
    private readonly Boards.Fever.BoardFeverRepository _fever = new();
    private readonly EreignisRepository _ereignisse = new();
    private readonly Boards.Termine.BoardTerminRepository _termine = new();
    private readonly Boards.Anwendungen.BoardAnwendungRepository _bindungen = new();

    // Haken der Wettlaufproben: läuft mit dem Namen des Schritts nach jedem Kopierschritt der Klassen.
    internal Func<string, CancellationToken, Task>? Haken { get; init; }

    public async Task<Kopierergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string vorlageSlug, string rohtitel,
        CancellationToken ct = default)
    {
        var hatKeineSitzung = benutzer.Zugang != Zugangsart.Sitzung;
        if (hatKeineSitzung)
        {
            return new Kopierergebnis.OhneZugang(SitzungErforderlich: true);
        }

        var titel = Boardtitelpruefung.Pruefe(rohtitel);
        if (titel is TitelUngueltig ungueltig)
        {
            return new Kopierergebnis.TitelAbgewiesen(ungueltig.Grund);
        }

        var istVorlagenadresse = Boardslug.KannEinSlugSein(vorlageSlug);
        if (!istVorlagenadresse)
        {
            return new Kopierergebnis.VorlageUnbekannt();
        }

        var boardtitel = (Boardtitel)titel;
        var jetzt = uhr.GetUtcNow();
        (Kopierergebnis Ergebnis, GeschriebenesEreignis? Ereignis) ausgang;
        try
        {
            ausgang = await _sql.MitVerbindungAsync(verbindung, sql =>
                sql.InTransaktionAsync(tx => KopiereUnterSperreAsync(tx, benutzer, vorlageSlug, boardtitel, jetzt, ct), ct), ct);
        }
        catch (SchluesselBereitsVergebenException)
        {
            return new Kopierergebnis.SlugVergeben(boardtitel.Slug);
        }

        if (ausgang.Ereignis is { } ereignis)
        {
            await verteiler.MeldenAsync(ereignis);
        }

        return ausgang.Ergebnis;
    }

    private async Task<(Kopierergebnis, GeschriebenesEreignis?)> KopiereUnterSperreAsync(SqlTransaktion tx,
        AngemeldeterBenutzer benutzer, string vorlageSlug, Boardtitel titel, DateTimeOffset jetzt, CancellationToken ct)
    {
        var kopiererIstAktiv = await _benutzer.SperreAktivenAsync(tx, benutzer.Id, ct);
        if (!kopiererIstAktiv)
        {
            return (new Kopierergebnis.OhneZugang(SitzungErforderlich: false), null);
        }

        var vorlageId = await _boards.SperreVorlageAsync(tx, vorlageSlug, ct);
        if (vorlageId is not int id)
        {
            return (new Kopierergebnis.VorlageUnbekannt(), null);
        }

        var vorlagenrecht = await RechteRepository.LiesVorlagenrechtUnterSperreAsync(tx, id, benutzer, ct);
        return vorlagenrecht switch
        {
            null => (new Kopierergebnis.VorlageUnbekannt(), null),
            Boardstufe.Administrator => await SchreibeKopieAsync(tx, id, benutzer, titel, jetzt, ct),
            _ => (new Kopierergebnis.RechtFehlt(id), null)
        };
    }

    private async Task<(Kopierergebnis, GeschriebenesEreignis?)> SchreibeKopieAsync(SqlTransaktion tx, int vorlageId,
        AngemeldeterBenutzer benutzer, Boardtitel titel, DateTimeOffset jetzt, CancellationToken ct)
    {
        var kreis = await _kreise.EigenenAnlegenAsync(tx, titel.Slug, ct);
        var boardId = await _boards.BoardEinfuegenAsync(tx, titel, kreis.Id, benutzer.Id, jetzt, ct);
        var spalten = await _boards.SpaltenKopierenAsync(tx, vorlageId, boardId, benutzer.Id, jetzt, ct);
        await _info.KopierenAsync(tx, vorlageId, boardId, benutzer, jetzt, ct);
        await _transkripte.WertKopierenAsync(tx, vorlageId, boardId, benutzer.Id, jetzt, ct);
        await _klassen.KlassenwahlKopierenAsync(tx, vorlageId, boardId, benutzer.Id, jetzt, ct);
        await HakenAsync("nach-der-klassenwahl", ct);
        await _klassen.KlassenKopierenAsync(tx, vorlageId, boardId, benutzer.Id, jetzt, ct);
        await _berichtsbasis.BerichtsbasisKopierenAsync(tx, vorlageId, boardId, spalten.Abbildung, benutzer.Id, jetzt, ct);
        await HakenAsync("nach-der-berichtsbasis", ct);
        await _termine.TermineKopierenAsync(tx, vorlageId, boardId, benutzer.Id, jetzt, ct);
        await _fever.FeverKopierenAsync(tx, vorlageId, boardId, benutzer.Id, jetzt, ct);
        await HakenAsync("nach-dem-fever", ct);
        await _bindungen.BindungenKopierenAsync(tx, vorlageId, boardId, benutzer.Id, jetzt, ct);
        await _rechte.GewaehrenAsync(tx, boardId, benutzer, Boardstufe.Administrator, jetzt, ct);
        var ereignis = await _ereignisse.BoardDupliziertAnhaengenAsync(tx, boardId, vorlageId, benutzer, titel.Titel, jetzt, ct);
        return (new Kopierergebnis.Dupliziert(new Board(boardId, titel.Slug, titel.Titel, spalten.Spalten, kreis)), ereignis);
    }

    private async Task HakenAsync(string schritt, CancellationToken ct)
    {
        if (Haken is not null)
        {
            await Haken(schritt, ct);
        }
    }
}
