using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Anwendungsregister.Kuerzelwechsel;

// Haken für Wettlaufproben: vorDerRegistersperre hält den Wechsel nach der Vorprüfung, bevor er die Sperre nimmt (Angriffsmatrix I0201 G20);
// vorDemSchreiben hält ihn unter der Sperre nach dem Vergleich (G28).
internal sealed class AnwendungskuerzelRepository(string verbindungszeichenfolge, Func<CancellationToken, Task>? vorDemSchreiben = null,
    Func<CancellationToken, Task>? vorDerRegistersperre = null)
{
    private const string LiesZiel = """
        SELECT Id, Kuerzel, Name, Repository
          FROM dbo.Anwendung
         WHERE CONVERT(NVARCHAR(8), Kuerzel) COLLATE Latin1_General_100_BIN2 = @Kuerzel
           AND DATALENGTH(CONVERT(NVARCHAR(8), Kuerzel)) = DATALENGTH(@Kuerzel);
        """;
    private static readonly string ZaehleFolgen = $$"""
        SELECT (
                   SELECT COUNT(DISTINCT AufgabeId)
                     FROM dbo.AufgabeHerkunft
                    WHERE AnwendungId = @AnwendungId
               ),
               (
                   SELECT COUNT(*)
                     FROM dbo.Aufgabe a
                     LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
                    WHERE LOWER(a.Titel) COLLATE Latin1_General_100_BIN2 LIKE @AmAnfang
                       OR LOWER(a.Titel) COLLATE Latin1_General_100_BIN2 LIKE @NachGrenze
                       OR LOWER(b.Text) COLLATE Latin1_General_100_BIN2 LIKE @AmAnfang
                       OR LOWER(b.Text) COLLATE Latin1_General_100_BIN2 LIKE @NachGrenze
               ),
               (
                   SELECT COUNT(*)
                     FROM dbo.BoardInfo i
                     JOIN dbo.Board b ON b.Id = i.BoardId
                    WHERE {{Boardzustand.NichtGeloescht("b")}}
                      AND (LOWER(i.Text) COLLATE Latin1_General_100_BIN2 LIKE @AmAnfang
                       OR LOWER(i.Text) COLLATE Latin1_General_100_BIN2 LIKE @NachGrenze)
               );
        """;
    private const string Wechsle = """
        UPDATE dbo.Anwendung
           SET Kuerzel = @Neu, GeaendertAm = @Zeit, GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @Id;
        """;

    private readonly SqlZugriff _zugriff = new();

    internal async Task<AnwendungskuerzelZiel?> LiesZielAsync(string kuerzel, CancellationToken ct)
    {
        var zeilen = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesZiel, [new("@Kuerzel", kuerzel)], LiesZielzeile, ct), ct);
        return zeilen.SingleOrDefault();
    }

    internal async Task<bool> IstVergebenAsync(string kuerzel, CancellationToken ct)
    {
        var zahlen = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(AnwendungRepository.ZaehleGleichesKuerzel, [new("@Kuerzel", kuerzel)], LeseZahl, ct), ct);
        return zahlen.Single() > 0;
    }

    internal Task<Anwendungskuerzelfolgen> ZaehleFolgenAsync(AnwendungskuerzelZiel ziel, CancellationToken ct) =>
        _zugriff.MitVerbindungAsync(verbindungszeichenfolge,
            verbindung => verbindung.InTransaktionAsync(tx => ZaehleFolgenAsync(tx, ziel, ct), ct), ct);

    internal static async Task<Anwendungskuerzelfolgen> ZaehleFolgenAsync(
        SqlTransaktion tx, AnwendungskuerzelZiel ziel, CancellationToken ct)
    {
        var kuerzel = ziel.Anwendung.Kuerzel;
        Abfrageparameter[] parameter = [new("@AnwendungId", ziel.Id), new("@AmAnfang", $"{kuerzel}:%"),
            new("@NachGrenze", $"%[^a-z0-9]{kuerzel}:%")];
        const int timeoutFuerInstanzweiteTextsucheInSekunden = 120;
        var zahlen = await tx.LiesAsync(ZaehleFolgen, parameter, leser => new Anwendungskuerzelfolgen(
            leser.GetInt32(0), leser.GetInt32(1), leser.GetInt32(2)), ct, timeoutFuerInstanzweiteTextsucheInSekunden);
        return zahlen.Single();
    }

    internal async Task<AnwendungskuerzelErgebnis> WechsleAsync(AnwendungskuerzelZiel ziel, string neu,
        int benutzerId, DateTimeOffset zeit, CancellationToken ct, int? bestaetigteAnwendungId = null)
    {
        try
        {
            return await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(tx => WechsleUnterSperreAsync(tx, ziel, neu, benutzerId, zeit, bestaetigteAnwendungId, ct), ct), ct);
        }
        catch (SqlException fehler) when (fehler.Number == 2627)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.kuerzel-vergeben");
        }
    }

    private async Task<AnwendungskuerzelErgebnis> WechsleUnterSperreAsync(SqlTransaktion tx, AnwendungskuerzelZiel ziel,
        string neu, int benutzerId, DateTimeOffset zeit, int? bestaetigteAnwendungId, CancellationToken ct)
    {
        if (vorDerRegistersperre is not null)
        {
            await vorDerRegistersperre(ct);
        }

        await AnwendungRepository.ZaehleUnterSperreAsync(tx, ct);
        var zeilen = await tx.LiesAsync(LiesZiel, [new("@Kuerzel", ziel.Anwendung.Kuerzel)], LiesZielzeile, ct);
        var aktuell = zeilen.SingleOrDefault();
        if (aktuell is null)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.unbekannt");
        }

        var bestaetigteAnwendungWurdeAusgetauscht = bestaetigteAnwendungId.HasValue && bestaetigteAnwendungId.Value != aktuell.Id;
        if (bestaetigteAnwendungWurdeAusgetauscht)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.ausgetauscht");
        }

        var zielBestehtNoch = aktuell.Id == ziel.Id;
        if (!zielBestehtNoch)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.unbekannt");
        }

        var zahlen = await tx.LiesAsync(AnwendungRepository.ZaehleGleichesKuerzel, [new("@Kuerzel", neu)], LeseZahl, ct);
        var istVergeben = zahlen.Single() > 0;
        if (istVergeben)
        {
            return new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.kuerzel-vergeben");
        }

        if (vorDemSchreiben is not null)
        {
            await vorDemSchreiben(ct);
        }

        Abfrageparameter[] parameter = [new("@Neu", neu), new("@Id", ziel.Id), new("@Zeit", zeit), new("@BenutzerId", benutzerId)];
        await tx.FuehreAusAsync(Wechsle, parameter, ct);
        return new AnwendungskuerzelErgebnis.Gewechselt(aktuell.Anwendung with { Kuerzel = neu }, ziel.Id);
    }

    private static int LeseZahl(SqlDataReader leser) => leser.GetInt32(0);

    private static AnwendungskuerzelZiel LiesZielzeile(SqlDataReader leser)
    {
        string? repository = null;
        if (!leser.IsDBNull(3))
        {
            repository = leser.GetString(3);
        }

        return new AnwendungskuerzelZiel(leser.GetInt32(0), new Anwendung(leser.GetString(1), leser.GetString(2), repository));
    }
}

internal sealed record AnwendungskuerzelZiel(int Id, Anwendung Anwendung);
