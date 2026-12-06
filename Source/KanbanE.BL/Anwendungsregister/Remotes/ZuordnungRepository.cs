using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Anwendungsregister.Remotes;

// Datenhoheit über dbo.AnwendungRemote (ADR-0050, Entscheidung 2-A): die ganze Liste einer Anwendung wird in einer Transaktion ersetzt.
// Sperrfolge: Zeile der Anwendung (dieselbe wie bei Herkunft und Entfernen), dann die Zeilen der Remotes in Reihenfolge des Kürzels
// (eine Folge für alle, darum kein Kreis zwischen zwei Anwendungen mit gemeinsamen Remotes), dann schreiben.
public sealed class ZuordnungRepository
{
    private const string LiesAnwendungsId = """
        SELECT Id
          FROM dbo.Anwendung
         WHERE Kuerzel = CONVERT(VARCHAR(8), @Kuerzel)
           AND DATALENGTH(CONVERT(NVARCHAR(8), Kuerzel)) = DATALENGTH(@Kuerzel);
        """;
    private const string LoescheListe = """
        DELETE
          FROM dbo.AnwendungRemote
         WHERE AnwendungId = @AnwendungId;
        """;
    private const string FuegeEin = """
        INSERT INTO dbo.AnwendungRemote (AnwendungId, RemoteId, Pfad, KlonenVon)
             VALUES (@AnwendungId, @RemoteId, @Pfad, @KlonenVon);
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly Func<CancellationToken, Task>? _nachDemSperren;
    private readonly Func<CancellationToken, Task>? _nachDemLoeschen;
    private readonly SqlZugriff _zugriff = new();

    public ZuordnungRepository(string verbindungszeichenfolge) : this(verbindungszeichenfolge, null, null) { }

    // Die Haken machen die Wettläufe deterministisch: einer nach dem Auflösen und Sperren der Remotes, einer zwischen Löschen und Einfügen.
    internal ZuordnungRepository(string verbindungszeichenfolge, Func<CancellationToken, Task>? nachDemSperren,
        Func<CancellationToken, Task>? nachDemLoeschen)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
        _nachDemSperren = nachDemSperren;
        _nachDemLoeschen = nachDemLoeschen;
    }

    internal Task<Zuordnungsstand> SetzeAsync(string kuerzel, IReadOnlyList<Zuordnungseingabe> liste, CancellationToken ct = default) =>
        _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => SetzeUnterSperreAsync(transaktion, kuerzel, liste, ct), ct), ct);

    private async Task<Zuordnungsstand> SetzeUnterSperreAsync(SqlTransaktion transaktion, string kuerzel,
        IReadOnlyList<Zuordnungseingabe> liste, CancellationToken ct)
    {
        var ids = await transaktion.LiesAsync(LiesAnwendungsId, [new("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        var istAnwendungDa = ids.Count == 1 && await AnwendungRepository.SperreAsync(transaktion, ids[0], ct);
        if (!istAnwendungDa)
        {
            return new Zuordnungsstand(Zuordnungsausgang.AnwendungUnbekannt, null);
        }

        var anwendungId = ids[0];
        var remoteIds = await SperreRemotesAsync(transaktion, liste, ct);
        if (remoteIds is null)
        {
            return new Zuordnungsstand(Zuordnungsausgang.RemoteUnbekannt, null);
        }

        if (_nachDemSperren is not null)
        {
            await _nachDemSperren(ct);
        }

        await transaktion.FuehreAusAsync(LoescheListe, [new("@AnwendungId", anwendungId)], ct);
        if (_nachDemLoeschen is not null)
        {
            await _nachDemLoeschen(ct);
        }

        foreach (var eintrag in liste)
        {
            await transaktion.FuehreAusAsync(FuegeEin, [new("@AnwendungId", anwendungId), new("@RemoteId", remoteIds[eintrag.Remote]),
                new("@Pfad", eintrag.Pfad), new("@KlonenVon", eintrag.KlonenVon)], ct);
        }

        var ansicht = await AnwendungRepository.LiesAnsichtAsync(transaktion, anwendungId, ct);
        return new Zuordnungsstand(Zuordnungsausgang.Erfolg, ansicht);
    }

    // Kürzel → Id, jeder Remote unter seiner Sperre bis zum Ende der Transaktion; fehlt einer, ist die Liste abgewiesen (null).
    private static async Task<Dictionary<string, int>?> SperreRemotesAsync(SqlTransaktion transaktion, IReadOnlyList<Zuordnungseingabe> liste,
        CancellationToken ct)
    {
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var kuerzel in liste.Select(eintrag => eintrag.Remote).Order(StringComparer.Ordinal))
        {
            var id = await GitRemoteRepository.SperreAsync(transaktion, kuerzel, ct);
            if (id is not int remoteId)
            {
                return null;
            }

            ids[kuerzel] = remoteId;
        }

        return ids;
    }
}
