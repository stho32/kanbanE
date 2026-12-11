using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Personen;

// Lesefragen zum Kopf X-KanbanE-Wer (A00120): keine Sperre, kein Zwischenspeicher, jeder Aufruf fragt frisch.
// Der Vergleich ist binär und gleich lang: SQL Server füllt beim Vergleich mit Leerzeichen auf, auch unter BIN2.
public sealed class PersonenkuerzelRepository
{
    private const string LiesPerson = """
        SELECT p.Id, p.Kuerzel, p.Name, p.Art, p.StillgelegtAm
          FROM dbo.Person p
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel);
        """;

    private const string ZaehleAbgeloeste = """
        SELECT COUNT(*)
          FROM dbo.Kuerzelregister r
         WHERE r.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(r.Kuerzel)                     = DATALENGTH(@Kuerzel)
           AND r.AbgeloestAm IS NOT NULL;
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly SqlZugriff _zugriff = new();

    public PersonenkuerzelRepository(string verbindungszeichenfolge)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
    }

    internal async Task<PersonZuKuerzel?> LiesPersonZuKuerzelAsync(string kuerzel, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Kuerzel", kuerzel)];
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesPerson, parameter, AlsPerson, ct), ct);
        return zeilen.SingleOrDefault();
    }

    internal async Task<bool> IstKuerzelAbgeloestAsync(string kuerzel, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Kuerzel", kuerzel)];
        var anzahl = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(ZaehleAbgeloeste, parameter, leser => leser.GetInt32(0), ct), ct);
        return anzahl.Single() > 0;
    }

    private static PersonZuKuerzel AlsPerson(SqlDataReader leser)
    {
        DateTimeOffset? stillgelegtAm = null;
        var istStillgelegt = !leser.IsDBNull(4);
        if (istStillgelegt)
        {
            stillgelegtAm = leser.GetFieldValue<DateTimeOffset>(4);
        }

        return new PersonZuKuerzel(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), (Personenart)leser.GetByte(3), stillgelegtAm);
    }
}
