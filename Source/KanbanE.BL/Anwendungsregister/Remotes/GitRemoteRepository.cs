using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Anwendungsregister.Remotes;

// Datenhoheit über dbo.GitRemote (ADR-0050). Das Kürzel ist ein änderbares Attribut; verwiesen wird nur über die Id.
public sealed class GitRemoteRepository
{
    private const int MaximaleAnzahl = 20;
    private const string KuerzelIndex = "UQ_GitRemote_Kuerzel";
    private const string NameIndex = "UX_GitRemote_Name";
    private const string LiesRemotes = """
        SELECT r.Kuerzel, r.Name, r.Basis, COUNT(a.AnwendungId)
          FROM dbo.GitRemote r
          LEFT JOIN dbo.AnwendungRemote a ON a.RemoteId = r.Id
         GROUP BY r.Kuerzel, r.Name, r.Basis
         ORDER BY r.Kuerzel;
        """;
    private const string ZaehleRemotesUnterSperre = """
        SELECT COUNT(*)
          FROM dbo.GitRemote WITH (UPDLOCK, HOLDLOCK, INDEX(PK_GitRemote));
        """;
    private const string FuegeEin = """
        INSERT INTO dbo.GitRemote (Kuerzel, Name, Basis, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@Kuerzel, @Name, @Basis, @GeaendertAm, @BenutzerId);
        """;
    // Kuerzel ist BIN2 und VARCHAR: der Vergleich ist binär, ohne Auffüllung der Zeichenfolge (Angriffsmatrix I0202 A7).
    private const string Aendere = """
        UPDATE dbo.GitRemote
           SET Kuerzel = @Kuerzel, Name = @Name, Basis = @Basis, GeaendertAm = @GeaendertAm,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Bisher)
           AND DATALENGTH(CONVERT(NVARCHAR(8), Kuerzel)) = DATALENGTH(@Bisher);
        """;
    // Sperrfolge Remote → Zuordnungen (wie beim Entfernen der Anwendung): wer zuordnet, hält die Zeile des Remotes bis zum Commit.
    private const string SperreRemote = """
        SELECT Id, Name, Basis
          FROM dbo.GitRemote WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel)
           AND DATALENGTH(CONVERT(NVARCHAR(8), Kuerzel)) = DATALENGTH(@Kuerzel);
        """;
    private const string ZaehleZuordnungen = """
        SELECT COUNT(*)
          FROM dbo.AnwendungRemote WITH (UPDLOCK, HOLDLOCK)
         WHERE RemoteId = @Id;
        """;
    private const string Entferne = """
        DELETE
          FROM dbo.GitRemote
         WHERE Id = @Id;
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly Func<CancellationToken, Task>? _nachDemZaehlen;
    private readonly SqlZugriff _zugriff = new();

    public GitRemoteRepository(string verbindungszeichenfolge) : this(verbindungszeichenfolge, null) { }

    internal GitRemoteRepository(string verbindungszeichenfolge, Func<CancellationToken, Task>? nachDemZaehlen)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
        _nachDemZaehlen = nachDemZaehlen;
    }

    internal async Task<IReadOnlyList<GitRemote>> LiesAsync(CancellationToken ct = default) =>
        await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesRemotes, [], LiesRemote, ct), ct);

    internal async Task<Remoteausgang> AnlegenAsync(GitRemoteeingabe remote, int benutzerId, DateTimeOffset jetzt, CancellationToken ct = default)
    {
        Abfrageparameter[] parameter = [new("@Kuerzel", remote.Kuerzel), new("@Name", remote.Name), new("@Basis", remote.Basis),
            new("@GeaendertAm", jetzt), new("@BenutzerId", benutzerId)];
        try
        {
            return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => LegeUnterSperreAnAsync(transaktion, parameter, ct), ct), ct);
        }
        catch (SqlException fehler) when (VerletztEinenBekanntenSchluessel(fehler))
        {
            return AusgangDerEindeutigkeit(fehler);
        }
    }

    internal async Task<Remoteausgang> AendernAsync(string bisher, GitRemoteeingabe remote, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct = default)
    {
        Abfrageparameter[] parameter = [new("@Bisher", bisher), new("@Kuerzel", remote.Kuerzel), new("@Name", remote.Name),
            new("@Basis", remote.Basis), new("@GeaendertAm", jetzt), new("@BenutzerId", benutzerId)];
        try
        {
            var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.FuehreAusAsync(Aendere, parameter, ct), ct);
            if (zeilen == 0)
            {
                return Remoteausgang.Unbekannt;
            }

            return Remoteausgang.Erfolg;
        }
        catch (SqlException fehler) when (VerletztEinenBekanntenSchluessel(fehler))
        {
            return AusgangDerEindeutigkeit(fehler);
        }
    }

    internal Task<Remoteentfernausgang> EntfernenAsync(string kuerzel, CancellationToken ct = default) =>
        _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => EntferneUnterSperreAsync(transaktion, kuerzel, ct), ct), ct);

    // Der Remote mit diesem Kürzel (Id, Name, Basis) unter der Sperre, die bis zum Ende der Transaktion hält; null, wenn es keinen gibt.
    internal static async Task<Gesperrterremote?> SperreAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var remotes = await transaktion.LiesAsync(SperreRemote, [new("@Kuerzel", kuerzel)],
            leser => new Gesperrterremote(leser.GetInt32(0), leser.GetString(1), leser.GetString(2)), ct);
        if (remotes.Count == 0)
        {
            return null;
        }

        return remotes[0];
    }

    private async Task<Remoteentfernausgang> EntferneUnterSperreAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var gesperrt = await SperreAsync(transaktion, kuerzel, ct);
        if (gesperrt is not { } remote)
        {
            return new Remoteentfernausgang(Remoteausgang.Unbekannt, 0);
        }

        var remoteId = remote.Id;

        Abfrageparameter[] parameter = [new("@Id", remoteId)];
        var anwendungen = (await transaktion.LiesAsync(ZaehleZuordnungen, parameter, leser => leser.GetInt32(0), ct)).Single();
        var istInGebrauch = anwendungen > 0;
        if (istInGebrauch)
        {
            return new Remoteentfernausgang(Remoteausgang.Verwendet, anwendungen);
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        try
        {
            await transaktion.FuehreAusAsync(Entferne, parameter, ct);
        }
        catch (SqlException fehler) when (fehler.Number == 547)
        {
            // Sicherheitsnetz: der Fremdschlüssel ohne Kaskade hält eine Zuordnung, die nach dem Zählen entstand; die Zahl wird neu gelesen.
            var neu = (await transaktion.LiesAsync(ZaehleZuordnungen, parameter, leser => leser.GetInt32(0), ct)).Single();
            return new Remoteentfernausgang(Remoteausgang.Verwendet, neu);
        }

        return new Remoteentfernausgang(Remoteausgang.Erfolg, 0);
    }

    private async Task<Remoteausgang> LegeUnterSperreAnAsync(SqlTransaktion transaktion, IReadOnlyCollection<Abfrageparameter> parameter,
        CancellationToken ct)
    {
        var zahlen = await transaktion.LiesAsync(ZaehleRemotesUnterSperre, [], leser => leser.GetInt32(0), ct);
        var istObergrenzeErreicht = zahlen.Single() >= MaximaleAnzahl;
        if (istObergrenzeErreicht)
        {
            return Remoteausgang.ZuViele;
        }

        if (_nachDemZaehlen is not null)
        {
            await _nachDemZaehlen(ct);
        }

        await transaktion.FuehreAusAsync(FuegeEin, parameter, ct);
        return Remoteausgang.Erfolg;
    }

    // 2627 (Bedingung) und 2601 (Index) tragen den Namen des verletzten Schlüssels; nur dieser unterscheidet Kürzel und Name. Der doppelte
    // Wert in Klammern ist Eingabe und zählt nicht (ein Name „UQ_GitRemote_Kuerzel“ ist kein verletztes Kürzel).
    private static bool VerletztEinenBekanntenSchluessel(SqlException fehler) =>
        NenntSchluessel(fehler, KuerzelIndex) || NenntSchluessel(fehler, NameIndex);

    private static Remoteausgang AusgangDerEindeutigkeit(SqlException fehler)
    {
        if (NenntSchluessel(fehler, KuerzelIndex))
        {
            return Remoteausgang.KuerzelVergeben;
        }

        return Remoteausgang.NameVergeben;
    }

    private static bool NenntSchluessel(SqlException fehler, string schluessel) =>
        SqlEindeutigkeitsverletzung.NenntSchluessel(fehler.Number, fehler.Message, schluessel);

    private static GitRemote LiesRemote(SqlDataReader leser) => new(leser.GetString(0), leser.GetString(1), leser.GetString(2), leser.GetInt32(3));
}
