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

    private const string LegeGlobalenKreisAn = """
        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             OUTPUT INSERTED.Id, INSERTED.Kennung, INSERTED.Letzte
             VALUES ('global', @Kennung, 0);
        """;

    // Ordinal, nie in der Kollation der Datenbank: dort sind NUM, num und NUM mit Leerzeichen am Ende dieselbe Kennung (Angriffsmatrix I0025 P7).
    private const string LiesGlobalenKreis = """
        SELECT k.Id, k.Kennung, k.Letzte
          FROM dbo.Nummernkreis k
         WHERE k.Art = 'global'
           AND k.Kennung COLLATE Latin1_General_100_BIN2_UTF8 = CONVERT(VARCHAR(8), @Praefix) COLLATE Latin1_General_100_BIN2_UTF8;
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

    private const string ReserviereNummern = """
        DECLARE @Gezogen TABLE (Letzte BIGINT NOT NULL);

        UPDATE dbo.Nummernkreis
           SET Letzte = Letzte + @Anzahl
        OUTPUT INSERTED.Letzte INTO @Gezogen
         WHERE Id = @KreisId;

        SELECT Letzte
          FROM @Gezogen;
        """;

    // Eine einzige Anweisung für `anzahl` Nummern (ADR-0122 Entscheidung 5): die erste gehört der ersten Zeile; ein Rollback gibt alle zurück. Die Sperre hält bis zum Commit.
    public async Task<long> ReserviereAsync(SqlTransaktion transaktion, int kreisId, int anzahl, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@KreisId", kreisId), new("@Anzahl", anzahl)];
        var letzte = await transaktion.LiesAsync(ReserviereNummern, parameter, leser => leser.GetInt64(0), ct);
        return letzte.Single() - anzahl + 1;
    }

    public async Task<GlobalerNummernkreis> GlobalenAnlegenAsync(SqlTransaktion transaktion, string praefix, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Kennung", praefix)];
        try
        {
            var kreise = await transaktion.LiesAsync(LegeGlobalenKreisAn, parameter, LiesGlobalen, ct);
            return kreise.Single();
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "UQ_Nummernkreis_Art_Kennung"))
        {
            throw new SchluesselBereitsVergebenException(fehler);
        }
    }

    public async Task<GlobalerNummernkreis?> LiesGlobalenAsync(SqlTransaktion transaktion, string praefix, CancellationToken ct)
    {
        var istGueltig = Nummernkreispraefix.IstGueltig(praefix);
        if (!istGueltig)
        {
            return null;
        }

        Abfrageparameter[] parameter = [new("@Praefix", praefix)];
        var kreise = await transaktion.LiesAsync(LiesGlobalenKreis, parameter, LiesGlobalen, ct);
        return kreise.SingleOrDefault();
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

    private static GlobalerNummernkreis LiesGlobalen(SqlDataReader leser) => new(leser.GetInt32(0), leser.GetString(1), leser.GetInt64(2));

    private static EigenerNummernkreis LiesKreis(SqlDataReader leser) => new(leser.GetInt32(0), leser.GetString(1), leser.GetInt64(2));
}
