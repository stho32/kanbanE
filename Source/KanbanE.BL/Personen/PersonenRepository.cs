using System.Text.Json;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Personen;

public sealed class PersonenRepository
{
    private const int Obergrenze = 1000;
    private const string ZaehleUnterAnlagesperre = """
        SELECT COUNT(*)
          FROM dbo.Person WITH (UPDLOCK, HOLDLOCK);
        """;

    private const string LegePersonAn = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
        OUTPUT inserted.Id
             VALUES (@Kuerzel, @Name, @Art, @AngelegtAm, @AngelegtVonBenutzerId)
        """;

    private const string LegeNochAktiveStill = """
        UPDATE dbo.Person
           SET StillgelegtAm = @StillgelegtAm
         WHERE Id            = @Id
           AND StillgelegtAm IS NULL;
        """;

    private const string LiesBekannteKuerzel = """
        SELECT p.Kuerzel
          FROM dbo.Person p
          JOIN OPENJSON(@Kuerzel) j ON p.Kuerzel COLLATE Latin1_General_100_BIN2 = j.value COLLATE Latin1_General_100_BIN2;
        """;

    // Kürzel bestehen nur aus Kleinbuchstaben und Ziffern; der Vergleich unterscheidet darum Groß- und Kleinschreibung.
    public async Task<IReadOnlyList<string>> UnbekannteKuerzelAsync(SqlTransaktion transaktion, IReadOnlyList<string> kuerzel, CancellationToken ct)
    {
        if (kuerzel.Count == 0)
        {
            return [];
        }

        Abfrageparameter[] parameter = [new("@Kuerzel", JsonSerializer.Serialize(kuerzel))];
        var bekannte = await transaktion.LiesAsync(LiesBekannteKuerzel, parameter, leser => leser.GetString(0), ct);
        var bekannteKuerzel = new HashSet<string>(bekannte, StringComparer.Ordinal);
        var unbekannte = new List<string>();
        foreach (var eintrag in kuerzel)
        {
            var istUnbekannt = !bekannteKuerzel.Contains(eintrag);
            if (istUnbekannt)
            {
                unbekannte.Add(eintrag);
            }
        }

        return unbekannte;
    }

    public async Task<int> LegeAnAsync(SqlTransaktion transaktion, NeuePerson person, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter>
        {
            new("@Kuerzel", person.Kuerzel),
            new("@Name", person.Name),
            new("@Art", (byte)person.Art),
            new("@AngelegtAm", person.AngelegtAm),
            new("@AngelegtVonBenutzerId", WertOderDbNull(person.AngelegtVonBenutzerId))
        };
        var ids = await transaktion.LiesAsync(LegePersonAn, parameter, leser => leser.GetInt32(0), ct);
        return ids[0];
    }

    // Die Person bleibt lesbar (Zeiten, Zuständigkeiten, Liste); stillgelegt fehlt sie nur in der Auswahl (ADR-0043, I0134).
    public async Task<bool> StilllegenAsync(SqlTransaktion transaktion, int personId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", personId), new("@StillgelegtAm", zeitpunkt)];
        var stillgelegt = await transaktion.FuehreAusAsync(LegeNochAktiveStill, parameter, ct);
        return stillgelegt == 1;
    }

    internal async Task<(Personenspeicherung Ausgang, int? Id)> LegeUnterObergrenzeAnAsync(
        SqlTransaktion transaktion, NeuePerson person, CancellationToken ct)
    {
        var hatPlatz = await HatPlatzUnterAnlagesperreAsync(transaktion, ct);
        if (!hatPlatz)
        {
            return (Personenspeicherung.ZuViele, null);
        }

        try
        {
            var id = await LegeAnAsync(transaktion, person, ct);
            return (Personenspeicherung.Angelegt, id);
        }
        catch (SqlException fehler) when (Kuerzelverletzung.LiegtVor(fehler.Number, fehler.Message))
        {
            return (Personenspeicherung.KuerzelVergeben, null);
        }
    }

    internal async Task<bool> HatPlatzUnterAnlagesperreAsync(SqlTransaktion transaktion, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(ZaehleUnterAnlagesperre, [], leser => leser.GetInt32(0), ct);
        return anzahl.Single() < Obergrenze;
    }

    private static object WertOderDbNull(int? benutzerId)
    {
        if (benutzerId is int handelnder)
        {
            return handelnder;
        }

        return DBNull.Value;
    }
}
