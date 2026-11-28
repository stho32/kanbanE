using System.Diagnostics;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Start;

namespace KanbanE.BL.Migrationen;

public sealed class MigrationEinspielen
{
    private readonly Journal _journal = new();

    public async Task EinspielenAsync(SqlVerbindung verbindung, Migration migration, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        try
        {
            await verbindung.InTransaktionAsync(async transaktion =>
            {
                var uhr = Stopwatch.StartNew();
                await transaktion.FuehreAusAsync(migration.Sql, [], ct);
                uhr.Stop();

                await _journal.FuegeEinAsync(transaktion, migration, zeitpunkt, (int)uhr.ElapsedMilliseconds, ct);
                return 0;
            }, ct);
        }
        catch (Exception fehler) when (fehler is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            var grund = verbindung.Fehlergrund(fehler);
            throw new StartVerweigertException(Startcode.Migration, $"Migration {migration.Name} gescheitert: {grund}", fehler);
        }
    }
}
