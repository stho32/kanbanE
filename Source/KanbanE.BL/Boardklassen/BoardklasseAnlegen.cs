using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Eine eigene Klasse anlegen (ADR-0082 Entscheidung 4, N1, N2): am Ende der Liste des Boards, unter der Sperre der Boardzeile, höchstens 50 je Board. Unter „keine“ wird die Quelle
// in derselben Transaktion `eigene` (die Liste beginnt mit dieser Klasse); unter „vorgabe“ gilt die Vorgabe und es wird nichts geschrieben. Ein neuer Schlüssel zählt an den
// Grenzen des einen Schreibortes (KlassenRepository.FuehreSchluesselEinAsync), ein bekannter nie.
public sealed class BoardklasseAnlegen
{
    private const int MaximaleKlassenJeBoard = 50;
    private readonly Boardklassenzugang _zugang;
    private readonly KlassenRepository _schluessel;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly BoardKlassenRepository _klassen = new();
    private readonly EreignisRepository _ereignisse = new();

    // Die Themen der Kontrastprobe; nur die Proben setzen andere als die der Instanz (mit den echten Themen besteht jede Hexfarbe).
    internal Klassenthemen Themen { get; init; } = Klassenthemen.Instanz;

    public BoardklasseAnlegen(Boardklassenzugang zugang, KlassenRepository schluessel, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, schluessel, uhr, verteiler, null) { }

    internal BoardklasseAnlegen(Boardklassenzugang zugang, KlassenRepository schluessel, TimeProvider uhr, IEreignisverteiler verteiler,
        Func<CancellationToken, Task>? vorSperre)
    {
        _zugang = zugang;
        _schluessel = schluessel;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
    }

    public async Task<Boardklassenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, string? schluessel, string? bezeichnung,
        string? farbe, CancellationToken ct)
    {
        var geprueft = Klassenangaben.Pruefe(vorpruefung.BoardId, schluessel, bezeichnung, farbe, Themen);
        if (geprueft.Klasse is not { } klasse)
        {
            return geprueft.Abweisung!;
        }

        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => LegeAnAsync(tx, benutzer, vorpruefung.BoardId, klasse, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Boardklassenergebnis> LegeAnAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, Klasse klasse, List<GeschriebenesEreignis> weckrufe,
        CancellationToken ct)
    {
        var quelle = await _klassen.LiesQuelleAsync(tx, boardId, ct);
        if (quelle == Klassenquelle.Vorgabe)
        {
            return new Boardklassenergebnis.VorgabeGilt(boardId);
        }

        var istObergrenzeErreicht = quelle == Klassenquelle.Eigene && await _klassen.ZaehleZeilenAsync(tx, boardId, ct) >= MaximaleKlassenJeBoard;
        if (istObergrenzeErreicht)
        {
            return new Boardklassenergebnis.ZuViele(boardId);
        }

        var hatSchluessel = await _klassen.LiesZeileAsync(tx, boardId, klasse.Schluessel, ct) is not null;
        if (hatSchluessel)
        {
            return new Boardklassenergebnis.SchluesselVergeben(boardId);
        }

        var hatBezeichnung = await _klassen.HatBezeichnungAsync(tx, boardId, klasse.Bezeichnung, 0, ct);
        if (hatBezeichnung)
        {
            return new Boardklassenergebnis.BezeichnungVergeben(boardId);
        }

        var klasseId = await _schluessel.FuehreSchluesselEinAsync(tx, klasse.Schluessel, benutzer.Id, ct);
        if (klasseId is not int id)
        {
            return new Boardklassenergebnis.Erschoepft(boardId);
        }

        var jetzt = _uhr.GetUtcNow();
        if (quelle == Klassenquelle.Keine)
        {
            await _klassen.SetzeQuelleAsync(tx, boardId, Klassenquelle.Eigene, benutzer.Id, jetzt, ct);
        }

        await _klassen.LegeZeileAnAsync(tx, boardId, id, klasse.Bezeichnung, klasse.Farbe, benutzer.Id, jetzt, ct);
        weckrufe.Add(await _ereignisse.KlassenAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.KlasseAngelegt, null,
            new { klasseId = id, bezeichnung = klasse.Bezeichnung, farbe = klasse.Farbe }, jetzt, ct));
        return new Boardklassenergebnis.Angelegt(boardId, klasse);
    }
}
