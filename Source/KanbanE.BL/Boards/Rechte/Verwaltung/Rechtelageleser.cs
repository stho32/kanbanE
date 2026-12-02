using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Sperrfolge Benutzer vor Board vor BoardRecht (ADR-0043, ADR-0046); der Aufrufer wird unter der Sperre erneut gelesen.
internal sealed class Rechtelageleser(RechteRepository rechte, BenutzeranzeigeRepository benutzer)
{
    public async Task<Rechtelage> SperreUndLiesAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, int boardId, string kuerzel,
        bool zielSperren, CancellationToken ct)
    {
        var ziel = await LiesZielAsync(tx, kuerzel, zielSperren, ct);
        var boardBesteht = await rechte.SperreBoardAsync(tx, boardId, ct);
        var zeileDesAufrufers = await rechte.SperreZeileAsync(tx, boardId, aufrufer.Id, ct);
        Rechtzeile? zeileDesZiels = null;
        if (ziel is not null)
        {
            zeileDesZiels = await rechte.SperreZeileAsync(tx, boardId, ziel.Id, ct);
        }

        var administratoren = await rechte.ZaehleAdministratorenAsync(tx, boardId, ct);
        return new Rechtelage(boardBesteht, aufrufer.IstSuperadmin, zeileDesAufrufers, ziel, zeileDesZiels, administratoren);
    }

    private Task<Zielbenutzer?> LiesZielAsync(SqlTransaktion tx, string kuerzel, bool zielSperren, CancellationToken ct)
    {
        if (zielSperren)
        {
            return benutzer.SperreAktivenNachKuerzelAsync(tx, kuerzel, ct);
        }

        return benutzer.LiesAktivenNachKuerzelAsync(tx, kuerzel, ct);
    }
}
