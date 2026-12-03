using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Aufgabensignale;

// Einziger Schreiber von dbo.AufgabeSignal; jeder Aufruf läuft unter der Sperre der Aufgabe (AufgabenRepository.SperreStandAsync),
// darum sind Zählen und Einfügen eins (Angriffsmatrix I0110 S2, S4, S5).
internal sealed class AufgabensignalRepository
{
    private const string ZaehleSignale = """
        SELECT COUNT(*),
               ISNULL(SUM(CASE WHEN SignalId = @SignalId THEN 1 ELSE 0 END), 0)
          FROM dbo.AufgabeSignal
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string FuegeSignalEin = """
        INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId)
             VALUES (@AufgabeId, @SignalId);
        """;

    // „unverändert“ entscheidet die Zahl der gelöschten Zeilen, keine Vorab-Suche (S1).
    private const string EntferneSignal = """
        DELETE
          FROM dbo.AufgabeSignal
         WHERE AufgabeId = @AufgabeId
           AND SignalId = @SignalId;
        """;

    public async Task<Signalbestand> ZaehleAsync(SqlTransaktion transaktion, Guid aufgabeId, int signalId, CancellationToken ct)
    {
        var bestaende = await transaktion.LiesAsync(ZaehleSignale, Parameter(aufgabeId, signalId),
            leser => new Signalbestand(leser.GetInt32(0), leser.GetInt32(1) > 0), ct);
        return bestaende.Single();
    }

    public async Task FuegeEinAsync(SqlTransaktion transaktion, Guid aufgabeId, int signalId, CancellationToken ct)
    {
        await transaktion.FuehreAusAsync(FuegeSignalEin, Parameter(aufgabeId, signalId), ct);
    }

    public async Task<bool> EntferneAsync(SqlTransaktion transaktion, Guid aufgabeId, int signalId, CancellationToken ct)
    {
        var entfernt = await transaktion.FuehreAusAsync(EntferneSignal, Parameter(aufgabeId, signalId), ct);
        return entfernt > 0;
    }

    private static Abfrageparameter[] Parameter(Guid aufgabeId, int signalId) => [new("@AufgabeId", aufgabeId), new("@SignalId", signalId)];
}

internal sealed record Signalbestand(int Anzahl, bool IstGetragen);
