using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Personen;

public sealed class PersonenRepository
{
    private const string LegePersonAn = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
        OUTPUT inserted.Id
             VALUES (@Kuerzel, @Name, @Art, @AngelegtAm, @AngelegtVonBenutzerId)
        """;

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

    private static object WertOderDbNull(int? benutzerId)
    {
        if (benutzerId is int handelnder)
        {
            return handelnder;
        }

        return DBNull.Value;
    }
}
