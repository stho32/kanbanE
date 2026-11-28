using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Nummernkreise;

internal sealed class NummernkreisRepository
{
    private const string LegeEigenenKreisAn = """
        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             OUTPUT INSERTED.Id, INSERTED.Kennung, INSERTED.Letzte
             VALUES ('eigen', @Kennung, 0);
        """;

    public async Task<EigenerNummernkreis> EigenenAnlegenAsync(SqlTransaktion transaktion, string slug, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Kennung", slug)];
        try
        {
            var kreise = await transaktion.LiesAsync(LegeEigenenKreisAn, parameter, LiesKreis, ct);
            return kreise.Single();
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "UQ_Nummernkreis_Art_Kennung"))
        {
            throw new SchluesselBereitsVergebenException(fehler);
        }
    }

    private static EigenerNummernkreis LiesKreis(SqlDataReader leser) => new(leser.GetInt32(0), leser.GetString(1), leser.GetInt64(2));
}
