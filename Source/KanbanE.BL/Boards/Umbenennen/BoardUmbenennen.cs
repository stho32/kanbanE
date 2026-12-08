using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Umbenennen;

public sealed class BoardUmbenennen
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<CancellationToken, Task>? _nachSperre;
    private readonly SqlZugriff _sql = new();
    private readonly BoardRepository _boards = new();
    private readonly EreignisRepository _ereignisse = new();
    private readonly RechteRepository _rechte;

    public BoardUmbenennen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, null, null) { }

    internal BoardUmbenennen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler,
        Func<CancellationToken, Task>? vorSperre = null, Func<CancellationToken, Task>? nachSperre = null)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _nachSperre = nachSperre;
        _rechte = new RechteRepository(verbindung);
    }

    public async Task<Boardtitelzugriff> PruefeZugriffAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Boardtitelzugriff.BoardUnbekannt();
        }

        var darfUmbenennen = RechteRepository.Darf(benutzer, board, Boardstufe.Administrator);
        if (!darfUmbenennen)
        {
            return new Boardtitelzugriff.KeinRecht(board.Id);
        }

        return new Boardtitelzugriff.Erlaubt(board.Id, board.Slug);
    }

    internal async Task<Umbenennergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, string rohtitel, CancellationToken ct = default)
    {
        var zugriff = await PruefeZugriffAsync(benutzer, slug, ct);
        return zugriff switch
        {
            Boardtitelzugriff.Erlaubt erlaubt => await AusfuehrenAsync(benutzer, erlaubt, rohtitel, ct),
            Boardtitelzugriff.KeinRecht verboten => new Umbenennergebnis.KeinRecht(verboten.BoardId),
            Boardtitelzugriff.BoardUnbekannt => new Umbenennergebnis.BoardUnbekannt(),
            _ => throw new InvalidOperationException("Unbekannter Boardtitelzugriff.")
        };
    }

    public async Task<Umbenennergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Boardtitelzugriff.Erlaubt vorpruefung,
        string rohtitel, CancellationToken ct)
    {
        if (_vorSperre is not null)
        {
            await _vorSperre(ct);
        }

        var (ergebnis, weckruf) = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => BenenneGesperrtUmAsync(tx, benutzer, vorpruefung, rohtitel, ct), ct), ct);
        if (weckruf is not null)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<(Umbenennergebnis Ergebnis, GeschriebenesEreignis? Weckruf)> BenenneGesperrtUmAsync(
        SqlTransaktion tx, AngemeldeterBenutzer benutzer, Boardtitelzugriff.Erlaubt vorpruefung, string rohtitel, CancellationToken ct)
    {
        var alterTitel = await _boards.SperreTitelAsync(tx, vorpruefung.BoardId, ct);
        if (alterTitel is null)
        {
            return (new Umbenennergebnis.BoardUnbekannt(), null);
        }

        var stufe = await _rechte.LiesWirksameStufeAsync(tx, benutzer, vorpruefung.BoardId, ct);
        if (stufe is null)
        {
            return (new Umbenennergebnis.BoardUnbekannt(), null);
        }

        var darfUmbenennen = stufe >= Boardstufe.Administrator;
        if (!darfUmbenennen)
        {
            return (new Umbenennergebnis.KeinRecht(vorpruefung.BoardId), null);
        }

        var titel = Boardtitelpruefung.Pruefe(rohtitel);
        if (titel is TitelUngueltig abgewiesen)
        {
            return (new Umbenennergebnis.TitelAbgewiesen(vorpruefung.BoardId, abgewiesen.Grund), null);
        }

        var neuerTitel = ((Boardtitel)titel).Titel;
        var titelIstUnveraendert = string.Equals(alterTitel, neuerTitel, StringComparison.Ordinal);
        if (titelIstUnveraendert)
        {
            return (new Umbenennergebnis.Unveraendert(vorpruefung.Slug, alterTitel), null);
        }

        if (_nachSperre is not null)
        {
            await _nachSperre(ct);
        }

        var jetzt = _uhr.GetUtcNow();
        await _boards.TitelSetzenAsync(tx, vorpruefung.BoardId, neuerTitel, benutzer.Id, jetzt, ct);
        var weckruf = await _ereignisse.BoardUmbenanntAnhaengenAsync(tx, vorpruefung.BoardId, benutzer, alterTitel, neuerTitel, jetzt, ct);
        return (new Umbenennergebnis.Umbenannt(vorpruefung.BoardId, vorpruefung.Slug, neuerTitel), weckruf);
    }
}
