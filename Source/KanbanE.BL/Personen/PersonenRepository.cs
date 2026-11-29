using System.Text.Json;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Personen;

public sealed class PersonenRepository
{
    private const string LegePersonAn = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
        OUTPUT inserted.Id
             VALUES (@Kuerzel, @Name, @Art, @AngelegtAm, @AngelegtVonBenutzerId)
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

    private static object WertOderDbNull(int? benutzerId)
    {
        if (benutzerId is int handelnder)
        {
            return handelnder;
        }

        return DBNull.Value;
    }
}
