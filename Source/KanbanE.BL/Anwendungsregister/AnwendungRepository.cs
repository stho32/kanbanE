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
    private const string LiesAnsichten = Anwendungsabfrage.Auswahl + Anwendungsabfrage.Ordnung;
    private const string LiesAnsicht = Anwendungsabfrage.Auswahl + """

         WHERE a.Kuerzel = CONVERT(VARCHAR(8), @Kuerzel)
           AND DATALENGTH(CONVERT(NVARCHAR(8), a.Kuerzel)) = DATALENGTH(@Kuerzel)
        """ + Anwendungsabfrage.Ordnung;
    private const string LiesAnsichtDerId = Anwendungsabfrage.Auswahl + """

         WHERE a.Id = @Id
        """ + Anwendungsabfrage.Ordnung;
    private const string LoescheZuordnungen = """
        DELETE
          FROM dbo.AnwendungRemote
         WHERE AnwendungId = @Id;
        """;
    private const string ZaehleAnwendungenUnterSperre = """
        SELECT COUNT(*)
          FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Anwendung));
        """;
    // Ein abgelöstes Kürzel bleibt vergeben, auch wenn daneben der Name schon belegt ist.
    internal const string ZaehleGleichesKuerzel = """
        SELECT COUNT(*)
          FROM dbo.Anwendungskuerzelregister
         WHERE CONVERT(NVARCHAR(8), Kuerzel) COLLATE Latin1_General_100_BIN2 = @Kuerzel
           AND DATALENGTH(CONVERT(NVARCHAR(8), Kuerzel)) = DATALENGTH(@Kuerzel);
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
    // Nach der gemeinsamen Registersperre: erst die Anwendung, dann ihre Herkünfte (Angriffsmatrix I0108 E6).
    private const string LiesIdFuerEntfernen = """
        SELECT Id
          FROM dbo.Anwendung
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel);
        """;
    // Herkunft oder Commit-Verweis hält die Anwendung fest; eine Aufgabe mit beidem zählt einmal (R00138, ADR-0092 Festlegung 10).
    private const string ZaehleAufgabenMitHerkunft = """
        SELECT COUNT(DISTINCT AufgabeId)
          FROM (
                   SELECT AufgabeId
                     FROM dbo.AufgabeHerkunft WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
                    WHERE AnwendungId = @Id
                    UNION ALL
                   SELECT AufgabeId
                     FROM dbo.AufgabeCommit WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
                    WHERE AnwendungId = @Id
               ) verweise;
        """;
    // Boards, die die Anwendung halten: aktive und archivierte, nie gelöschte (PO #78). Ohne Sperrhinweis auf dbo.Board — die Sperrfolge Boardzeile → Anwendung bleibt unverletzt.
    private static readonly string ZaehleBindungen = $$"""
        SELECT CASE WHEN b.ArchiviertAm IS NULL THEN 0 ELSE 1 END, COUNT(*)
          FROM dbo.BoardAnwendung ba WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
          JOIN dbo.Board b ON b.Id = ba.BoardId
         WHERE ba.AnwendungId = @Id
           AND {{Boardzustand.NichtGeloescht("b")}}
         GROUP BY CASE WHEN b.ArchiviertAm IS NULL THEN 0 ELSE 1 END;
        """;
    // Die Bindungen gelöschter Boards halten nichts fest und fallen mit der Anwendung, in derselben Transaktion.
    private const string LoescheBindungen = """
        DELETE
          FROM dbo.BoardAnwendung
         WHERE AnwendungId = @Id;
        """;
    private const int FremdschluesselVerletzt = 547;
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
    // Alle Kürzel eines Aufrufs in einer Abfrage (A00147): als eine JSON-Liste, nie ein Parameter je Kürzel und nie ein zusammengebauter IN-Text.
    private const string LiesIdsFuerKuerzel = """
        SELECT a.Kuerzel, a.Id
          FROM dbo.Anwendung a
          JOIN OPENJSON(@Kuerzel) WITH (Kuerzel VARCHAR(8) '$') k ON k.Kuerzel COLLATE Latin1_General_100_BIN2 = a.Kuerzel;
        """;
    // Wer eine Herkunft setzt, hält den Primärschlüssel der Anwendung bis zum Commit. Die Registersperre wartet darauf (I0108 E6).
    private const string SperreAnwendung = """
        SELECT COUNT(*)
          FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
         WHERE Id = @Id;
        """;

    // Das Nachschlagen der Schnelleingabe (I0095): alle genannten Kürzel in einer Abfrage ohne Sperre. Wer anlegt, hält die gefundenen Anwendungen danach über ihren
    // Primärschlüssel (Seek wie beim Einzelweg, Sperrreihenfolge Aufgabe → Anwendung) bis zum Commit; das Entfernen wartet und findet danach die Herkunft.
    private const string NachschlagOhneSperre = """
        SELECT a.Kuerzel, a.Id
          FROM OPENJSON(@Kuerzel) WITH (Kuerzel VARCHAR(8) '$') k
          JOIN dbo.Anwendung a ON k.Kuerzel COLLATE Latin1_General_100_BIN2 = a.Kuerzel;
        """;

    private const string SperreAnwendungen = """
        SELECT a.Kuerzel, a.Id
          FROM OPENJSON(@Ids) WITH (Id INT '$') j
          JOIN dbo.Anwendung a WITH (UPDLOCK, HOLDLOCK, FORCESEEK) ON a.Id = j.Id;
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

    internal async Task<IReadOnlyList<Anwendungsansicht>> LiesAnsichtenAsync(CancellationToken ct = default)
    {
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesAnsichten, [], LiesZeile, ct), ct);
        return Anwendungsabfrage.Gruppiere(zeilen);
    }

    // Null, wenn dieses Kürzel nicht registriert ist (ein abgelöstes Kürzel ist es nicht mehr, Angriffsmatrix I0201 A1).
    internal async Task<Anwendungsansicht?> LiesAnsichtAsync(string kuerzel, CancellationToken ct = default)
    {
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesAnsicht, [new("@Kuerzel", kuerzel)], LiesZeile, ct), ct);
        return Anwendungsabfrage.Gruppiere(zeilen).SingleOrDefault();
    }

    // Dieselbe Abfrage in der Transaktion des Schreibens: die Antwort zeigt, was geschrieben wurde, nicht was danach daraus wurde.
    internal static async Task<Anwendungsansicht> LiesAnsichtAsync(SqlTransaktion transaktion, int id, CancellationToken ct)
    {
        var zeilen = await transaktion.LiesAsync(LiesAnsichtDerId, [new("@Id", id)], LiesZeile, ct);
        return Anwendungsabfrage.Gruppiere(zeilen).Single();
    }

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

    internal async Task<IReadOnlyDictionary<string, int>> IdsFuerKuerzelAsync(IReadOnlyCollection<string> kuerzel, CancellationToken ct = default)
    {
        var liste = System.Text.Json.JsonSerializer.Serialize(kuerzel);
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesIdsFuerKuerzel, [new("@Kuerzel", liste)], leser => (Kuerzel: leser.GetString(0), Id: leser.GetInt32(1)), ct), ct);
        return zeilen.ToDictionary(zeile => zeile.Kuerzel, zeile => zeile.Id, StringComparer.Ordinal);
    }

    internal static async Task<IReadOnlyDictionary<string, int>> SchlageNachAsync(SqlTransaktion transaktion, IReadOnlyList<string> kuerzel, bool sperren, CancellationToken ct)
    {
        var hatKandidaten = kuerzel.Count > 0;
        if (!hatKandidaten)
        {
            return new Dictionary<string, int>();
        }

        var zeilen = await transaktion.LiesAsync(NachschlagOhneSperre, [new("@Kuerzel", System.Text.Json.JsonSerializer.Serialize(kuerzel))],
            leser => (Kuerzel: leser.GetString(0), Id: leser.GetInt32(1)), ct);
        var hatGefunden = zeilen.Count > 0;
        if (sperren && hatGefunden)
        {
            var ids = System.Text.Json.JsonSerializer.Serialize(zeilen.Select(zeile => zeile.Id).Order());
            zeilen = await transaktion.LiesAsync(SperreAnwendungen, [new("@Ids", ids)], leser => (Kuerzel: leser.GetString(0), Id: leser.GetInt32(1)), ct);
        }

        return zeilen.ToDictionary(zeile => zeile.Kuerzel, zeile => zeile.Id, StringComparer.Ordinal);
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

    internal async Task<Entfernausgang> EntfernenAsync(string kuerzel, CancellationToken ct = default)
    {
        try
        {
            return await EntferneInEinerTransaktionAsync(kuerzel, ct);
        }
        catch (SqlException fehler) when (fehler.Number == FremdschluesselVerletzt)
        {
            // Der Riegel der Datenbank hat eine Bindung gefunden, die das Zählen nicht sah: ein zweiter Lauf zählt sie und meldet 409 statt eines Serverfehlers.
            return await EntferneInEinerTransaktionAsync(kuerzel, ct);
        }
    }

    private Task<Entfernausgang> EntferneInEinerTransaktionAsync(string kuerzel, CancellationToken ct) =>
        _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => EntferneUnterSperreAsync(transaktion, kuerzel, ct), ct), ct);

    private async Task<Entfernausgang> EntferneUnterSperreAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        await ZaehleUnterSperreAsync(transaktion, ct);
        var ids = await transaktion.LiesAsync(LiesIdFuerEntfernen, [new("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        if (ids.Count == 0)
        {
            return new Entfernausgang(Anwendungsausgang.Unbekannt, 0);
        }

        Abfrageparameter[] id = [new("@Id", ids[0])];
        var aufgaben = await transaktion.LiesAsync(ZaehleAufgabenMitHerkunft, id, leser => leser.GetInt32(0), ct);
        var istInGebrauch = aufgaben.Single() > 0;
        if (istInGebrauch)
        {
            return new Entfernausgang(Anwendungsausgang.Verwendet, aufgaben.Single());
        }

        var gebunden = await transaktion.LiesAsync(ZaehleBindungen, id, leser => (Archiviert: leser.GetInt32(0) == 1, Anzahl: leser.GetInt32(1)), ct);
        var boards = gebunden.Where(zeile => !zeile.Archiviert).Sum(zeile => zeile.Anzahl);
        var archiviert = gebunden.Where(zeile => zeile.Archiviert).Sum(zeile => zeile.Anzahl);
        var istGebunden = boards + archiviert > 0;
        if (istGebunden)
        {
            return new Entfernausgang(Anwendungsausgang.Gebunden, 0, boards, archiviert);
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        await transaktion.FuehreAusAsync(LoescheBindungen, id, ct);
        // Die Zuordnungen gehören zur Anwendung und halten sie nicht fest; die Remotes bleiben (R00057 K6). Eine Transaktion.
        await transaktion.FuehreAusAsync(LoescheZuordnungen, id, ct);
        await transaktion.FuehreAusAsync(Entferne, id, ct);
        return new Entfernausgang(Anwendungsausgang.Erfolg, 0);
    }

    private async Task<Anwendungsausgang> LegeUnterSperreAnAsync(SqlTransaktion transaktion,
        IReadOnlyCollection<Abfrageparameter> parameter, CancellationToken ct)
    {
        var anzahl = await ZaehleUnterSperreAsync(transaktion, ct);
        var istObergrenzeErreicht = anzahl >= MaximaleAnzahl;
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

    internal static async Task<int> ZaehleUnterSperreAsync(SqlTransaktion transaktion, CancellationToken ct)
    {
        var zahlen = await transaktion.LiesAsync(ZaehleAnwendungenUnterSperre, [], leser => leser.GetInt32(0), ct);
        return zahlen.Single();
    }

    private static Anwendungsausgang AusgangDerAenderung(int zeilen)
    {
        if (zeilen == 0)
        {
            return Anwendungsausgang.Unbekannt;
        }

        return Anwendungsausgang.Erfolg;
    }

    private static Anwendungsabfrage.Anwendungszeile LiesZeile(SqlDataReader leser)
    {
        string? repository = null;
        if (!leser.IsDBNull(2))
        {
            repository = leser.GetString(2);
        }

        Anwendungsabfrage.Zuordnungszeile? zuordnung = null;
        if (!leser.IsDBNull(3))
        {
            zuordnung = new Anwendungsabfrage.Zuordnungszeile(leser.GetString(3), leser.GetString(4), leser.GetString(5), leser.GetBoolean(6));
        }

        return new Anwendungsabfrage.Anwendungszeile(leser.GetString(0), leser.GetString(1), repository, zuordnung, leser.GetInt32(7));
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

internal enum Anwendungsausgang { Erfolg, Unbekannt, KuerzelVergeben, NameVergeben, ZuViele, Verwendet, Gebunden }

internal sealed record Entfernausgang(Anwendungsausgang Ausgang, int Aufgaben, int Boards = 0, int Archiviert = 0);
