using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Vorlieben;

// Einziger Typ, der dbo.Benutzervorliebe berührt (A00107): jede Abfrage trägt `WHERE BenutzerId = @BenutzerId`.
public sealed class VorliebenRepository(string verbindung) : IVorliebenzugriff
{
    private readonly SqlZugriff _sql = new();

    private const string LiesSatz = """
        SELECT Thema
          FROM dbo.Benutzervorliebe
         WHERE BenutzerId = @BenutzerId;
        """;

    // Die Sperre vor der Lesung (UPDLOCK, HOLDLOCK) macht „vorhanden?“ und „anlegen oder ändern“ zu einem Schritt:
    // zwei erste Schreibvorgänge gleichzeitig legen eine Zeile an, der zweite wartet und ändert sie (Angriffsmatrix I0163 G1).
    private const string SperreLiesPruefe = """
        SELECT COUNT(*)
          FROM dbo.Benutzervorliebe WITH (UPDLOCK, HOLDLOCK)
         WHERE BenutzerId = @BenutzerId;
        """;

    private const string Aendere = """
        UPDATE dbo.Benutzervorliebe
           SET Thema       = @Thema,
               GeaendertAm = @GeaendertAm
         WHERE BenutzerId  = @BenutzerId;
        """;

    private const string Lege = """
        INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm)
        VALUES (@BenutzerId, @Thema, @GeaendertAm);
        """;

    public async Task<Anzeigevorlieben?> LiesAsync(int benutzerId, CancellationToken ct)
    {
        try
        {
            var zeilen = await _sql.MitVerbindungAsync(verbindung,
                sql => sql.LiesAsync(LiesSatz, [new Abfrageparameter("@BenutzerId", benutzerId)], leser => leser.GetString(0), ct), ct);
            return ZuSatz(zeilen);
        }
        catch (SqlException fehler) when (!ct.IsCancellationRequested)
        {
            throw new VorliebenUeberlastetException(fehler);
        }
    }

    public async Task<Anzeigevorlieben> SetzeThemaAsync(int benutzerId, Thema thema, DateTimeOffset jetzt, CancellationToken ct)
    {
        try
        {
            await _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(async tx =>
            {
                Abfrageparameter[] parameter =
                [
                    new("@BenutzerId", benutzerId), new("@Thema", Themaregel.AlsWort(thema)), new("@GeaendertAm", jetzt)
                ];
                var vorhanden = await tx.LiesAsync(SperreLiesPruefe, [parameter[0]], leser => leser.GetInt32(0), ct);
                var hatZeile = vorhanden.Single() == 1;
                var anweisung = Lege;
                if (hatZeile)
                {
                    anweisung = Aendere;
                }

                return await tx.FuehreAusAsync(anweisung, parameter, ct);
            }, ct), ct);
            return new Anzeigevorlieben(thema);
        }
        catch (SqlException fehler) when (!ct.IsCancellationRequested)
        {
            throw new VorliebenUeberlastetException(fehler);
        }
    }

    private static Anzeigevorlieben? ZuSatz(List<string> zeilen)
    {
        if (zeilen.Count == 0)
        {
            return null;
        }

        var thema = Themaregel.Lies(zeilen[0]) ?? throw new InvalidOperationException("Die Datenbank hält ein Thema außerhalb der drei Werte.");
        return new Anzeigevorlieben(thema);
    }
}
