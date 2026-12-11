using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Ereignisse.Nachtragen;

// Die Kette Von → Nach bleibt in der Zeit wahr (ADR-0074): kein Spaltenwechsel vor dem letzten derselben Aufgabe auf demselben Board.
// Der Aufrufer liest unter der Boardsperre, sonst gilt der Stand vor einem gleichzeitigen Nachtrag.
internal sealed class VerlaufsgrenzeRepository
{
    private const string LiesLetztenWechsel = """
        SELECT MAX(Zeitpunkt)
          FROM dbo.Spaltenwechsel
         WHERE AufgabeId = @AufgabeId
           AND BoardId = @BoardId;
        """;

    public async Task<bool> LiegtVorVerlaufAsync(SqlTransaktion tx, Guid aufgabe, int board, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", aufgabe), new("@BoardId", board)];
        var letzte = await tx.LiesAsync(LiesLetztenWechsel, parameter, LiesZeitpunkt, ct);
        var letzterWechsel = letzte.Single();
        var hatBisherKeinenWechsel = letzterWechsel is null;
        if (hatBisherKeinenWechsel)
        {
            return false;
        }

        return zeitpunkt < letzterWechsel!.Value;
    }

    private static DateTimeOffset? LiesZeitpunkt(SqlDataReader leser)
    {
        var gibtEsKeinenWechsel = leser.IsDBNull(0);
        if (gibtEsKeinenWechsel)
        {
            return null;
        }

        return leser.GetDateTimeOffset(0);
    }
}
