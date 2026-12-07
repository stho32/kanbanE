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
        var remotes = await SperreRemotesAsync(transaktion, liste, ct);
        if (remotes is null)
        {
            return new Zuordnungsstand(Zuordnungsausgang.RemoteUnbekannt, null);
        }

        if (!IstJederGesehenerRemoteDerselbe(liste, remotes))
        {
            return new Zuordnungsstand(Zuordnungsausgang.RemoteGeaendert, null);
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
            await transaktion.FuehreAusAsync(FuegeEin, [new("@AnwendungId", anwendungId), new("@RemoteId", remotes[eintrag.Remote].Id),
                new("@Pfad", eintrag.Pfad), new("@KlonenVon", eintrag.KlonenVon)], ct);
        }

        var ansicht = await AnwendungRepository.LiesAnsichtAsync(transaktion, anwendungId, ct);
        return new Zuordnungsstand(Zuordnungsausgang.Erfolg, ansicht);
    }

    // Nennt ein Eintrag den gesehenen Stand, muss der Remote unter dem Kürzel heute genau dieser sein; ohne Angabe gilt das Kürzel wie bisher.
    private static bool IstJederGesehenerRemoteDerselbe(IReadOnlyList<Zuordnungseingabe> liste, Dictionary<string, Gesperrterremote> remotes) =>
        liste.All(eintrag => eintrag.Gesehen is null ||
            (eintrag.Gesehen.Name == remotes[eintrag.Remote].Name && eintrag.Gesehen.Basis == remotes[eintrag.Remote].Basis));

    // Kürzel → Remote, jeder unter seiner Sperre bis zum Ende der Transaktion; fehlt einer, ist die Liste abgewiesen (null).
    private static async Task<Dictionary<string, Gesperrterremote>?> SperreRemotesAsync(SqlTransaktion transaktion, IReadOnlyList<Zuordnungseingabe> liste,
        CancellationToken ct)
    {
        var remotes = new Dictionary<string, Gesperrterremote>(StringComparer.Ordinal);
        foreach (var kuerzel in liste.Select(eintrag => eintrag.Remote).Order(StringComparer.Ordinal))
        {
            var remote = await GitRemoteRepository.SperreAsync(transaktion, kuerzel, ct);
            if (remote is not { } gesperrt)
            {
                return null;
            }

            remotes[kuerzel] = gesperrt;
        }

        return remotes;
    }
}
