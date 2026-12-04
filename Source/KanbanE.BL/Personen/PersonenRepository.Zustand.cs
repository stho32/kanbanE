using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Personen;

// Bausteine des Zustandswechsels mit der Transaktion des Aufrufers (R00054): Person sperren, Zustand setzen, Ereignis per Id anhängen.
public sealed partial class PersonenRepository
{
    private const string EreignisartStillgelegt = "person.stillgelegt";
    private const string EreignisartZurueckgeholt = "person.zurueckgeholt";

    // Person vor Benutzer, wie beim Löschen eines Benutzers: ohne gemeinsame Reihenfolge verklemmen sich beide Wege.
    // Der Vergleich ist binär und gleich lang; die Zeilensperre hält die Person, bis die Transaktion endet.
    private const string SperrePersonNachKuerzel = """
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
          LEFT JOIN dbo.Benutzer b WITH (UPDLOCK, ROWLOCK) ON b.PersonId = p.Id
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel);
        """;

    private const string LegeNochStillgelegteZurueck = """
        UPDATE dbo.Person
           SET StillgelegtAm = NULL
         WHERE Id            = @Id
           AND StillgelegtAm IS NOT NULL;
        """;

    private const string FuegePersonenereignisAn = """
        INSERT INTO dbo.PersonEreignis (PersonId, Art, Zeitpunkt, BenutzerId)
             VALUES (@PersonId, @Art, @Zeitpunkt, @BenutzerId);
        """;

    internal async Task<Personenmerkmale?> SperreNachKuerzelAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var hatKuerzelform = Kuerzelregel.IstGueltig(kuerzel);
        if (!hatKuerzelform)
        {
            return null;
        }

        var personen = await transaktion.LiesAsync(SperrePersonNachKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)],
            leser => new Personenmerkmale(leser.GetInt32(0), leser.GetString(1), (Personenart)leser.GetByte(2), (Benutzerstand)leser.GetInt32(3),
                (Personenzustand)leser.GetInt32(4)),
            ct);
        return personen.SingleOrDefault();
    }

    internal async Task<bool> ZurueckholenAsync(SqlTransaktion transaktion, int personId, CancellationToken ct)
    {
        var zurueckgeholt = await transaktion.FuehreAusAsync(LegeNochStillgelegteZurueck, [new Abfrageparameter("@Id", personId)], ct);
        return zurueckgeholt == 1;
    }

    internal Task HaengeEreignisAnAsync(SqlTransaktion transaktion, int personId, Personenzustand neuerZustand, int handelnderBenutzerId,
        DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@PersonId", personId), new("@Art", EreignisartFuer(neuerZustand)), new("@Zeitpunkt", zeitpunkt), new("@BenutzerId", handelnderBenutzerId)
        ];
        return transaktion.FuehreAusAsync(FuegePersonenereignisAn, parameter, ct);
    }

    private static string EreignisartFuer(Personenzustand neuerZustand) => neuerZustand switch
    {
        Personenzustand.Stillgelegt => EreignisartStillgelegt,
        Personenzustand.Aktiv => EreignisartZurueckgeholt,
        _ => throw new ArgumentOutOfRangeException(nameof(neuerZustand), neuerZustand, "Unbekannter Zustand einer Person.")
    };
}
