using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Info;

public sealed class BoardInfoSetzen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly Infotakt _takt = new(uhr);
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BoardInfoRepository _info = new(verbindung);

    public async Task<Infosetzergebnis> SetzeAsync(AngemeldeterBenutzer benutzer, string slug, string? rohtext,
        JsonElement? rohversion, CancellationToken ct)
    {
        var textfehler = Infotextpruefung.PruefeText(rohtext, out var text, out var laenge);
        if (textfehler is not null)
        {
            return new Infosetzergebnis.InfoformUngueltig(textfehler);
        }

        var hatGueltigeVersion = Infotextpruefung.LiesVersion(rohversion, out var version);
        if (!hatGueltigeVersion)
        {
            return new Infosetzergebnis.InfoformUngueltig("info.version-ungueltig");
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Infosetzergebnis.InfoBoardNichtSichtbar();
        }

        var darfSetzen = RechteRepository.Darf(benutzer, board, Boardstufe.Bearbeiten);
        if (!darfSetzen)
        {
            return new Infosetzergebnis.InfoSchreibenNichtErlaubt(board.Id);
        }

        var darfJetztSetzen = _takt.Reserviere(board.Id);
        if (!darfJetztSetzen)
        {
            return new Infosetzergebnis.ZuSchnell(board.Id);
        }

        var schreibung = await _info.SchreibeAsync(board.Id, benutzer, text, version, uhr.GetUtcNow(), ct);
        return await MeldeSchreibungAsync(schreibung, board.Id, laenge);
    }

    private async Task<Infosetzergebnis> MeldeSchreibungAsync(Infoschreibung schreibung, int boardId, int laenge)
    {
        if (schreibung.Stand is null)
        {
            return new Infosetzergebnis.Veraltet(boardId);
        }

        if (schreibung.Meldung is null)
        {
            return new Infosetzergebnis.Unveraendert(schreibung.Stand);
        }

        await verteiler.MeldenAsync(schreibung.Meldung);
        return new Infosetzergebnis.Gesetzt(boardId, laenge, schreibung.Stand);
    }
}
