using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Commits;

// Einziger Schreiber von dbo.AufgabeCommit (A00147). Der Bestand einer Aufgabe kommt in einer Abfrage nach Nr (höchstens 500 Zeilen), alle Neuen gehen mit
// einer Anweisung hinein: die Zahl der Datenbankaufrufe hängt nicht von der Zahl der Verweise ab.
internal sealed class AufgabeCommitRepository
{
    private const string LiesBestand = """
        SELECT Nr, AnwendungId, Hash
          FROM dbo.AufgabeCommit
         WHERE AufgabeId = @AufgabeId
         ORDER BY Nr;
        """;

    private const string FuegeCommitsEin = """
        INSERT INTO dbo.AufgabeCommit (AufgabeId, Nr, AnwendungId, Hash)
        VALUES
        """;

    public async Task<Commitbestand> LiesBestandAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesBestand, [new("@AufgabeId", aufgabeId)],
            leser => (Nr: leser.GetInt32(0), Zeile: new Commitzeile(leser.GetInt32(1), leser.GetString(2))), ct);
        var hoechsteNr = 0;
        if (zeilen.Count > 0)
        {
            hoechsteNr = zeilen[^1].Nr;
        }

        return new Commitbestand(zeilen.Select(zeile => zeile.Zeile).ToList(), hoechsteNr);
    }

    // Nr ab dem Nachfolger der höchsten in der Reihenfolge des Aufrufs; lückenlos je Aufruf, weil die Sperre der Aufgabe jeden zweiten Schreiber aufhält.
    public async Task FuegeEinAsync(SqlTransaktion tx, Guid aufgabeId, int hoechsteNr, IReadOnlyList<Commitzeile> neue, CancellationToken ct)
    {
        var zeilen = new List<string>(neue.Count);
        var parameter = new List<Abfrageparameter> { new("@AufgabeId", aufgabeId) };
        for (var stelle = 0; stelle < neue.Count; stelle++)
        {
            zeilen.Add($"(@AufgabeId, @Nr{stelle}, @AnwendungId{stelle}, @Hash{stelle})");
            parameter.Add(new($"@Nr{stelle}", hoechsteNr + stelle + 1));
            parameter.Add(new($"@AnwendungId{stelle}", neue[stelle].AnwendungId));
            parameter.Add(new($"@Hash{stelle}", neue[stelle].Hash));
        }

        await tx.FuehreAusAsync(FuegeCommitsEin + string.Join(",\n", zeilen) + ";", parameter, ct);
    }
}
