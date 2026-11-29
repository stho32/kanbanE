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

    private const string ZieheNaechsteNummer = """
        DECLARE @Gezogen TABLE (Letzte BIGINT NOT NULL);

        UPDATE dbo.Nummernkreis
           SET Letzte = Letzte + 1
        OUTPUT INSERTED.Letzte INTO @Gezogen
         WHERE Id = @KreisId;

        SELECT Letzte
          FROM @Gezogen;
        """;

    // Die Sperre auf dem Zähler hält bis zum Commit; darum zieht das Anlegen die Nummer als letzten Schritt.
    public async Task<long> NaechsteAsync(SqlTransaktion transaktion, int kreisId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@KreisId", kreisId)];
        var nummern = await transaktion.LiesAsync(ZieheNaechsteNummer, parameter, leser => leser.GetInt64(0), ct);
        return nummern.Single();
    }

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
