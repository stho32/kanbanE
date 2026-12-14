using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Vorlieben;

// Einziger Typ, der dbo.Benutzervorliebe berührt (A00107): jede Abfrage trägt `WHERE BenutzerId = @BenutzerId`.
public sealed class VorliebenRepository(string verbindung) : IVorliebenzugriff
{
    private readonly SqlZugriff _sql = new();

    private const string LiesSatz = """
        SELECT Thema, Tastenkuerzel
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

    private const string AendereThema = """
        UPDATE dbo.Benutzervorliebe
           SET Thema = @Thema, GeaendertAm = @GeaendertAm
        OUTPUT inserted.Thema, inserted.Tastenkuerzel
         WHERE BenutzerId = @BenutzerId;
        """;

    private const string AendereTasten = """
        UPDATE dbo.Benutzervorliebe
           SET Tastenkuerzel = @Tastenkuerzel, GeaendertAm = @GeaendertAm
        OUTPUT inserted.Thema, inserted.Tastenkuerzel
         WHERE BenutzerId = @BenutzerId;
        """;

    private const string AendereBeide = """
        UPDATE dbo.Benutzervorliebe
           SET Thema = @Thema, Tastenkuerzel = @Tastenkuerzel, GeaendertAm = @GeaendertAm
        OUTPUT inserted.Thema, inserted.Tastenkuerzel
         WHERE BenutzerId = @BenutzerId;
        """;

    private const string Lege = """
        INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, Tastenkuerzel, GeaendertAm)
        OUTPUT inserted.Thema, inserted.Tastenkuerzel
        VALUES (@BenutzerId, COALESCE(@Thema, N'system'), COALESCE(@Tastenkuerzel, 1), @GeaendertAm);
        """;

    public async Task<Anzeigevorlieben?> LiesAsync(int benutzerId, CancellationToken ct)
    {
        try
        {
            var zeilen = await _sql.MitVerbindungAsync(verbindung,
                sql => sql.LiesAsync(LiesSatz, [new Abfrageparameter("@BenutzerId", benutzerId)], ZuSatz, ct), ct);
            return zeilen.SingleOrDefault();
        }
        catch (SqlException fehler) when (!ct.IsCancellationRequested)
        {
            throw new VorliebenUeberlastetException(fehler);
        }
    }

    public async Task<Anzeigevorlieben> SetzeAsync(int benutzerId, Vorliebenaenderung aenderung, DateTimeOffset jetzt, CancellationToken ct)
    {
        try
        {
            return await _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(async tx =>
            {
                object wort = DBNull.Value;
                if (aenderung.Thema is Thema thema) wort = Themaregel.AlsWort(thema);
                object tasten = DBNull.Value;
                if (aenderung.Tastenkuerzel is bool an) tasten = an;
                Abfrageparameter[] parameter =
                [
                    new("@BenutzerId", benutzerId), new("@Thema", wort),
                    new("@Tastenkuerzel", tasten), new("@GeaendertAm", jetzt)
                ];
                var vorhanden = await tx.LiesAsync(SperreLiesPruefe, [parameter[0]], leser => leser.GetInt32(0), ct);
                var hatZeile = vorhanden.Single() == 1;
                var anweisung = Lege;
                if (hatZeile)
                {
                    anweisung = aenderung switch
                    {
                        (null, bool) => AendereTasten,
                        (Thema, null) => AendereThema,
                        (Thema, bool) => AendereBeide,
                        _ => throw new InvalidOperationException("Leere Vorliebenänderung.")
                    };
                }

                var saetze = await tx.LiesAsync(anweisung, parameter, ZuSatz, ct);
                return saetze.Single();
            }, ct), ct);
        }
        catch (SqlException fehler) when (!ct.IsCancellationRequested)
        {
            throw new VorliebenUeberlastetException(fehler);
        }
    }

    private static Anzeigevorlieben ZuSatz(SqlDataReader leser)
    {
        if (Themaregel.Lies(leser.GetString(0)) is not Thema thema)
        {
            throw new InvalidOperationException("Unbekanntes Thema in der Datenbank.");
        }
        return new Anzeigevorlieben(thema, leser.GetBoolean(1));
    }
}
