using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Personen;

// Lesen der Person für „Anmeldung einrichten“ (R00059, Angriffsmatrix I0206 W1–W7): erst ohne Sperre finden, dann nach der Id sperren und prüfen.
public sealed partial class PersonenRepository
{
    // Der Vergleich ist binär und gleich lang: PK, „pk “ und Vollbreite treffen nie dieselbe Person wie pk. Ohne Sperrhinweis: unter RCSI ein Stand,
    // der bis zum Schreiben veraltet sein darf (Vorprüfung) oder nur die Id liefert, die der zweite Schritt unter der Sperre erneut prüft.
    private const string LiesPersonNachKuerzelOhneSperre = """
        SELECT p.Id, p.Name, p.Art,
               CASE
                   WHEN b.Id IS NULL
                   THEN 0
                   WHEN b.GeloeschtAm IS NULL
                   THEN 1
                   ELSE 2
               END AS Benutzerstand,
               CASE
                   WHEN p.StillgelegtAm IS NULL
                   THEN 0
                   ELSE 1
               END AS Zustand
          FROM dbo.Person        p
          LEFT JOIN dbo.Benutzer b ON b.PersonId = p.Id
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel);
        """;

    // Person vor Benutzer, wie beim Löschen eines Benutzers. Gesperrt wird über die Id: eine Abfrage über das Kürzel läse in einer kleinen Tabelle jede Person
    // und sperrte, was sie liest, und die Einrichtung für qa wartete auf die für pk. Die Prüfung des Kürzels unter der Sperre gilt der Umbenennung dazwischen:
    // ein Kürzel, das inzwischen eine andere Person trägt, trifft diese Zeile nicht mehr.
    private const string SperrePersonNachId = """
        SELECT p.Id, p.Name, p.Art,
               CASE
                   WHEN b.Id IS NULL
                   THEN 0
                   WHEN b.GeloeschtAm IS NULL
                   THEN 1
                   ELSE 2
               END AS Benutzerstand,
               CASE
                   WHEN p.StillgelegtAm IS NULL
                   THEN 0
                   ELSE 1
               END AS Zustand
          FROM dbo.Person        p WITH (UPDLOCK, ROWLOCK)
          LEFT JOIN dbo.Benutzer b WITH (UPDLOCK, ROWLOCK, FORCESEEK) ON b.PersonId = p.Id
         WHERE p.Id = @Id
           AND p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel);
        """;

    internal Task<Personenmerkmale?> LiesOhneSperreNachKuerzelAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct) =>
        LiesMerkmaleAsync(transaktion, LiesPersonNachKuerzelOhneSperre, [new Abfrageparameter("@Kuerzel", kuerzel)], kuerzel, ct);

    // Das erste Lesen der Transaktion: finden, dann sperren und unter der Sperre neu lesen. Nur dieser zweite Stand entscheidet.
    internal async Task<Personenmerkmale?> SperreFuerAnmeldungAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var gefunden = await LiesOhneSperreNachKuerzelAsync(transaktion, kuerzel, ct);
        if (gefunden is null)
        {
            return null;
        }

        return await LiesMerkmaleAsync(transaktion, SperrePersonNachId, [new Abfrageparameter("@Id", gefunden.Id), new Abfrageparameter("@Kuerzel", kuerzel)], kuerzel, ct);
    }

    private static async Task<Personenmerkmale?> LiesMerkmaleAsync(SqlTransaktion transaktion, string sql, IReadOnlyCollection<Abfrageparameter> parameter, string kuerzel,
        CancellationToken ct)
    {
        var hatKuerzelform = Kuerzelregel.IstGueltig(kuerzel);
        if (!hatKuerzelform)
        {
            return null;
        }

        var personen = await transaktion.LiesAsync(sql, parameter,
            leser => new Personenmerkmale(leser.GetInt32(0), leser.GetString(1), (Personenart)leser.GetByte(2), (Benutzerstand)leser.GetInt32(3),
                (Personenzustand)leser.GetInt32(4)),
            ct);
        return personen.SingleOrDefault();
    }
}
