using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Platzierung;

// Einziger Schreiber von dbo.Platz. Werte der Folge PlatzOben sind 0 oder kleiner und fallen; eine Neuordnung
// einer Spalte (Bewegen-Slices) vergibt nur Werte über 0 — so steht eine neu angelegte Karte vor allen anderen.
internal sealed class PlatzRepository
{
    private const string LiesErsteSpalte = """
        SELECT TOP (1) b.Id, b.Slug, k.Id, k.Kennung, s.Id, s.Name
          FROM dbo.Board b
          JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId
          JOIN dbo.Spalte s WITH (HOLDLOCK) ON s.BoardId = b.Id
         WHERE b.Id = @BoardId
           AND b.GeloeschtAm IS NULL
           AND s.EntferntAm IS NULL
         ORDER BY s.Position;
        """;

    private const string LiesGewaehlteSpalte = """
        SELECT b.Id, b.Slug, k.Id, k.Kennung, s.Id, s.Name
          FROM dbo.Board b
          JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId
          JOIN dbo.Spalte s WITH (HOLDLOCK) ON s.BoardId = b.Id
         WHERE b.Id = @BoardId
           AND b.GeloeschtAm IS NULL
           AND s.Id = @SpalteId
           AND s.EntferntAm IS NULL;
        """;

    private const string PlatziereOben = """
        INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
             VALUES (@BoardId, @SpalteId, NEXT VALUE FOR dbo.PlatzOben, @AufgabeId);
        """;

    // Die Spalte bleibt bis zum Ende der Transaktion unter Lesesperre: ein gleichzeitiges Entfernen wartet.
    public async Task<Anlageort?> LiesAnlageortAsync(SqlTransaktion transaktion, int boardId, int? spalteId, CancellationToken ct)
    {
        var sql = LiesErsteSpalte;
        List<Abfrageparameter> parameter = [new("@BoardId", boardId)];
        if (spalteId is int gewaehlt)
        {
            sql = LiesGewaehlteSpalte;
            parameter.Add(new("@SpalteId", gewaehlt));
        }

        var orte = await transaktion.LiesAsync(sql, parameter, LiesOrt, ct);
        return orte.SingleOrDefault();
    }

    public async Task PlatziereObenAsync(SqlTransaktion transaktion, Anlageort ort, Guid aufgabeId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", ort.BoardId), new("@SpalteId", ort.SpalteId), new("@AufgabeId", aufgabeId)];
        await transaktion.FuehreAusAsync(PlatziereOben, parameter, ct);
    }

    private static Anlageort LiesOrt(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2), leser.GetString(3), leser.GetInt32(4), leser.GetString(5));
}
