using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Anwendungsregister;

public sealed class AnwendungRepository
{
    private const int MaximaleAnzahl = 50;
    private const string LiesAnwendungen = """
        SELECT Kuerzel, Name, Repository
          FROM dbo.Anwendung
         ORDER BY Kuerzel;
        """;
    private const string ZaehleAnwendungenFuerAnlage = """
        SELECT COUNT(*)
          FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Anwendung));
        """;
    // Seit die Anwendung eine eigene Id hat (ADR-0049), prüft SQL Server die eindeutigen Schlüssel für Kürzel und Name
    // in keiner zugesicherten Reihenfolge; unter der Sperre der Anlage entscheidet darum diese Abfrage über „Kürzel vergeben“.
    private const string ZaehleGleichesKuerzel = """
        SELECT COUNT(*)
          FROM dbo.Anwendung
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel);
        """;
    private const string FuegeEin = """
        INSERT INTO dbo.Anwendung (Kuerzel, Name, Repository, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@Kuerzel, @Name, @Repository, @GeaendertAm, @BenutzerId);
        """;
    private const string Aendere = """
        UPDATE dbo.Anwendung
           SET Name = @Name, Repository = @Repository, GeaendertAm = @GeaendertAm,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel);
        """;
    // Sperrreihenfolge wie beim Setzen einer Herkunft (Angriffsmatrix I0108 E6): erst die Zeile der Anwendung, dann der Indexbereich ihrer
    // Herkünfte; gezählt werden Aufgaben, nicht Herkünfte (R1, R3).
    private const string SperreFuerEntfernen = """
        SELECT Id
          FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel);
        """;
    private const string ZaehleAufgabenMitHerkunft = """
        SELECT COUNT(DISTINCT AufgabeId)
          FROM dbo.AufgabeHerkunft WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
         WHERE AnwendungId = @Id;
        """;
    private const string Entferne = """
        DELETE
          FROM dbo.Anwendung
         WHERE Id = @Id;
        """;

    // Kuerzel ist BIN2: die Frage „welche Id hat dieses Kürzel“ vergleicht binär, ohne Präfix (Angriffsmatrix I0108 E8).
    private const string LiesIdFuerKuerzel = """
        SELECT Id
          FROM dbo.Anwendung
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel);
        """;
    // Wer eine Herkunft setzt, hält die Zeile der Anwendung bis zum Commit; das Entfernen der Anwendung wartet darauf (E6, R3, R4).
    // Gesucht wird über den geclusterten Primärschlüssel, FORCESEEK ändert daran nichts; gegen die Verklemmung mit dem Entfernen wirkt,
    // dass das Entfernen nach der Suche über das Kürzel dieselbe Zeilensperre nimmt (EntferneUnterSperreAsync).
    private const string SperreAnwendung = """
        SELECT COUNT(*)
          FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
         WHERE Id = @Id;
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly Func<CancellationToken, Task>? _nachDemZaehlen;
    private readonly SqlZugriff _zugriff = new();

    public AnwendungRepository(string verbindungszeichenfolge) : this(verbindungszeichenfolge, null) { }

    internal AnwendungRepository(string verbindungszeichenfolge, Func<CancellationToken, Task>? nachDemZaehlen)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
        _nachDemZaehlen = nachDemZaehlen;
    }

    internal async Task<IReadOnlyList<Anwendung>> LiesAsync(CancellationToken ct = default) =>
        await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesAnwendungen, [], LiesAnwendung, ct), ct);

    internal async Task<int?> IdFuerKuerzelAsync(string kuerzel, CancellationToken ct = default)
    {
        var ids = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesIdFuerKuerzel, [new("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct), ct);
        if (ids.Count == 0)
        {
            return null;
        }

        return ids[0];
    }

    internal static async Task<bool> SperreAsync(SqlTransaktion transaktion, int id, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(SperreAnwendung, [new("@Id", id)], leser => leser.GetInt32(0), ct);
        return anzahl.Single() == 1;
    }

    internal async Task<Anwendungsausgang> AnlegenAsync(Anwendung anwendung, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct = default)
    {
        var parameter = ParameterFuer(anwendung, benutzerId, jetzt);
        try
        {
            return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => LegeUnterSperreAnAsync(transaktion, parameter, ct), ct), ct);
        }
        catch (SqlException fehler) when (fehler.Number == 2627)
        {
            return Anwendungsausgang.KuerzelVergeben;
        }
        catch (SqlException fehler) when (fehler.Number == 2601)
        {
            return Anwendungsausgang.NameVergeben;
        }
    }

    internal async Task<Anwendungsausgang> AendernAsync(Anwendung anwendung, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct = default)
    {
        var parameter = ParameterFuer(anwendung, benutzerId, jetzt);
        try
        {
            var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.FuehreAusAsync(Aendere, parameter, ct), ct);
            return AusgangDerAenderung(zeilen);
        }
        catch (SqlException fehler) when (fehler.Number == 2601)
        {
            return Anwendungsausgang.NameVergeben;
        }
    }

    internal Task<Entfernausgang> EntfernenAsync(string kuerzel, CancellationToken ct = default) =>
        _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => EntferneUnterSperreAsync(transaktion, kuerzel, ct), ct), ct);

    private async Task<Entfernausgang> EntferneUnterSperreAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var ids = await transaktion.LiesAsync(SperreFuerEntfernen, [new("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        if (ids.Count == 0)
        {
            return new Entfernausgang(Anwendungsausgang.Unbekannt, 0);
        }

        // Die Suche über das Kürzel sperrt nur den Kürzel-Index; dieselbe Zeilensperre wie beim Setzen einer Herkunft ordnet beide.
        await SperreAsync(transaktion, ids[0], ct);
        Abfrageparameter[] id = [new("@Id", ids[0])];
        var aufgaben = await transaktion.LiesAsync(ZaehleAufgabenMitHerkunft, id, leser => leser.GetInt32(0), ct);
        var istInGebrauch = aufgaben.Single() > 0;
        if (istInGebrauch)
        {
            return new Entfernausgang(Anwendungsausgang.Verwendet, aufgaben.Single());
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        await transaktion.FuehreAusAsync(Entferne, id, ct);
        return new Entfernausgang(Anwendungsausgang.Erfolg, 0);
    }

    private async Task<Anwendungsausgang> LegeUnterSperreAnAsync(SqlTransaktion transaktion,
        IReadOnlyCollection<Abfrageparameter> parameter, CancellationToken ct)
    {
        var anzahl = await transaktion.LiesAsync(ZaehleAnwendungenFuerAnlage, [], leser => leser.GetInt32(0), ct);
        var istObergrenzeErreicht = anzahl.Single() >= MaximaleAnzahl;
        if (istObergrenzeErreicht)
        {
            return Anwendungsausgang.ZuViele;
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        var gleicheKuerzel = await transaktion.LiesAsync(ZaehleGleichesKuerzel, parameter, leser => leser.GetInt32(0), ct);
        var istKuerzelVergeben = gleicheKuerzel.Single() > 0;
        if (istKuerzelVergeben)
        {
            return Anwendungsausgang.KuerzelVergeben;
        }

        await transaktion.FuehreAusAsync(FuegeEin, parameter, ct);
        return Anwendungsausgang.Erfolg;
    }

    private static Anwendungsausgang AusgangDerAenderung(int zeilen)
    {
        if (zeilen == 0)
        {
            return Anwendungsausgang.Unbekannt;
        }

        return Anwendungsausgang.Erfolg;
    }

    private static Anwendung LiesAnwendung(SqlDataReader leser)
    {
        string? repository = null;
        if (!leser.IsDBNull(2))
        {
            repository = leser.GetString(2);
        }

        return new Anwendung(leser.GetString(0), leser.GetString(1), repository);
    }

    private static Abfrageparameter[] ParameterFuer(Anwendung anwendung, int benutzerId, DateTimeOffset jetzt)
    {
        object repository = DBNull.Value;
        if (anwendung.Repository is { } text)
        {
            repository = text;
        }

        return [new("@Kuerzel", anwendung.Kuerzel), new("@Name", anwendung.Name), new("@Repository", repository),
            new("@GeaendertAm", jetzt), new("@BenutzerId", benutzerId)];
    }
}

internal enum Anwendungsausgang { Erfolg, Unbekannt, KuerzelVergeben, NameVergeben, ZuViele, Verwendet }

internal sealed record Entfernausgang(Anwendungsausgang Ausgang, int Aufgaben);
