using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Spalten;

// Der gemeinsame Zugang der vier Handlungen an den Spalten (ADR-0078 Entscheidungen 4 und 8): Sitzung, Sichtbarkeit und Recht vor dem Körper
// ohne Sperre; danach jede Handlung in einer Transaktion, die als Erstes die Boardzeile sperrt (UPDLOCK) und das Recht unter der Sperre noch einmal liest.
// Die Spaltenschreiber schreiben die Boardzeile nie — nur so bleibt die Sperrfolge Board → Spalte → Platz ohne Wartekreis (X00007).
public sealed class Spaltenzugang(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly SpaltenRepository _spalten = new();
    private readonly RechteRepository _rechte = new(verbindung);

    public async Task<Spaltenzugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var hatSitzung = benutzer.Zugang == Zugangsart.Sitzung;
        if (!hatSitzung)
        {
            return new Spaltenzugriff.SitzungErforderlich();
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Spaltenzugriff.BoardUnbekannt();
        }

        var darfEinrichten = RechteRepository.Darf(benutzer, board, Boardstufe.Administrator);
        if (!darfEinrichten)
        {
            return new Spaltenzugriff.KeinRecht(board.Id);
        }

        return new Spaltenzugriff.Erlaubt(board.Id);
    }

    internal async Task<Spaltenergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId,
        Func<SqlTransaktion, Task<Spaltenergebnis>> aktion, Func<CancellationToken, Task>? vorSperre, CancellationToken ct)
    {
        var hatSitzung = benutzer.Zugang == Zugangsart.Sitzung;
        if (!hatSitzung)
        {
            return new Spaltenergebnis.SitzungErforderlich();
        }

        if (vorSperre is not null)
        {
            await vorSperre(ct);
        }

        return await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => PruefeUnterSperreAsync(tx, benutzer, boardId, aktion, ct), ct), ct);
    }

    private async Task<Spaltenergebnis> PruefeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId,
        Func<SqlTransaktion, Task<Spaltenergebnis>> aktion, CancellationToken ct)
    {
        var istAktiv = await _spalten.SperreBoardAsync(tx, boardId, ct);
        if (!istAktiv)
        {
            return new Spaltenergebnis.BoardUnbekannt();
        }

        var stufe = await _rechte.LiesWirksameStufeAsync(tx, benutzer, boardId, ct);
        if (stufe is null)
        {
            return new Spaltenergebnis.BoardUnbekannt();
        }

        var darfEinrichten = stufe >= Boardstufe.Administrator;
        if (!darfEinrichten)
        {
            return new Spaltenergebnis.KeinRecht(boardId);
        }

        return await aktion(tx);
    }
}
