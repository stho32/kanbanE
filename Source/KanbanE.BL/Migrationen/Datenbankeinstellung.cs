using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Start;

namespace KanbanE.BL.Migrationen;

// ADR-0031: Lesen ohne Hinweis liest den bestätigten Stand ohne Lesesperren (READ_COMMITTED_SNAPSHOT). Die Einstellung gehört der
// Datenbank, nicht einer Migrationsdatei: ALTER DATABASE läuft nicht in einer Transaktion (Fehler 226), die jede Migration umgibt.
public sealed class Datenbankeinstellung
{
    private const string Lies = "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID()";

    // Ohne ROLLBACK IMMEDIATE wartet das ALTER auf jede zweite offene Verbindung zur Datenbank.
    private const string Setze = "ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE";

    // Liefert wahr, wenn die Einstellung gesetzt werden musste.
    public async Task<bool> StelleSicherAsync(SqlVerbindung verbindung, CancellationToken ct)
    {
        try
        {
            var gesetzt = await verbindung.LiesAsync(Lies, [], leser => leser.GetBoolean(0), ct);
            if (gesetzt.Single())
            {
                return false;
            }

            await verbindung.FuehreAusAsync(Setze, [], ct);
            return true;
        }
        catch (Exception fehler) when (fehler is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            var grund = verbindung.Fehlergrund(fehler);
            throw new StartVerweigertException(Startcode.Migration,
                $"Datenbankeinstellung READ_COMMITTED_SNAPSHOT nicht setzbar (ALTER-Recht auf die Datenbank nötig, oder vorab von Hand setzen): {grund}", fehler);
        }
    }
}
