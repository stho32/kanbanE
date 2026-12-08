using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Nummernkreiszuordnung;

// Stellt ein Board auf einen globalen Kreis oder zurück auf seinen eigenen (R00100, ADR-0061 Entscheidung 2): Recht vor allem anderen, dann eine Transaktion mit
// Board gesperrt, Kreis nur gelesen, Spalte gesetzt und Ereignis. Der Zähler wird nicht angefasst; vorhandene Aufgaben behalten Kreis und Nummer.
public sealed class BoardNummernkreisSetzen(string verbindung, TimeProvider uhr, Func<CancellationToken, Task>? nachDemEreignis = null)
{
    public const string EigenerKreis = "eigen";

    private readonly SqlZugriff _sql = new();
    private readonly NummernkreiszuordnungRepository _zuordnung = new();
    private readonly BoardRepository _boards = new();
    private readonly EreignisRepository _ereignisse = new();

    public async Task<Nummernkreiszuordnung> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, string kreis, CancellationToken ct = default)
    {
        var darfPflegen = Instanzrecht.DarfNummernkreisePflegen(benutzer);
        if (!darfPflegen)
        {
            return new Nummernkreiszuordnung(Kreiszuordnungsausgang.KeinRecht, null);
        }

        var jetzt = uhr.GetUtcNow();
        return await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => StelleUmAsync(tx, benutzer, slug, kreis, jetzt, ct), ct), ct);
    }

    private async Task<Nummernkreiszuordnung> StelleUmAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, string slug, string kreis,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        var kannEinSlugSein = Boardslug.KannEinSlugSein(slug);
        var board = kannEinSlugSein ? await _zuordnung.SperreBoardAsync(tx, slug, ct) : null;
        if (board is null)
        {
            return new Nummernkreiszuordnung(Kreiszuordnungsausgang.BoardUnbekannt, null);
        }

        var ziel = await LiesZielAsync(tx, board, kreis, ct);
        if (ziel is null)
        {
            return new Nummernkreiszuordnung(Kreiszuordnungsausgang.KreisUnbekannt, null);
        }

        var stehtSchonAufDemKreis = ziel.KreisId == board.KreisId;
        if (stehtSchonAufDemKreis)
        {
            return new Nummernkreiszuordnung(Kreiszuordnungsausgang.Unveraendert, ziel.Sicht);
        }

        await _boards.NummernkreisSetzenAsync(tx, board.Id, ziel.KreisId, benutzer.Id, jetzt, ct);
        await _ereignisse.BoardNummernkreisGesetztAnhaengenAsync(tx, board.Id, benutzer, board.KreisId, ziel.KreisId, jetzt, ct);
        if (nachDemEreignis is not null)
        {
            await nachDemEreignis(ct);
        }

        return new Nummernkreiszuordnung(Kreiszuordnungsausgang.Gesetzt, ziel.Sicht);
    }

    private Task<Zuordnungsziel?> LiesZielAsync(SqlTransaktion tx, Zuordnungsboard board, string kreis, CancellationToken ct)
    {
        var willZurueckAufDenEigenenKreis = string.Equals(kreis, EigenerKreis, StringComparison.Ordinal);
        if (willZurueckAufDenEigenenKreis)
        {
            return _zuordnung.LiesEigenenAsync(tx, board.Slug, ct);
        }

        return _zuordnung.LiesGlobalenAsync(tx, kreis, ct);
    }
}
