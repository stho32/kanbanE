using System.Diagnostics;

namespace KanbanE.Datenzugriff.Migrationen;

public sealed class MigrationEinspielen
{
    private readonly Journal _journal = new();

    public async Task EinspielenAsync(SqlVerbindung verbindung, Migration migration, DateTimeOffset zeitpunkt, CancellationToken ct)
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
}
