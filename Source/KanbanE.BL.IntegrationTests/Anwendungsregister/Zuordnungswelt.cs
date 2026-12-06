using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.IntegrationTests.Aufgaben.Aufgabenherkunft;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// Gegeben die Remotes github und gitnas und die Anwendungen kd, gw, kd2 (R00057): die Welt der Integrationstests zu I0203.
internal sealed class Zuordnungswelt : IAsyncDisposable
{
    public static readonly GitRemoteeingabe Gitnas = GitRemoteRepositoryTests.Gitnas;
    public static readonly GitRemoteeingabe Github = GitRemoteRepositoryTests.Github;

    private Zuordnungswelt(Herkunftswelt welt) => Welt = welt;

    public Herkunftswelt Welt { get; }

    public string Verbindung => Welt.Verbindung;

    public GitRemoteRepository Remotes => new(Verbindung);

    public AnwendungRepository Anwendungen => new(Verbindung);

    public static async Task<Zuordnungswelt> AnlegenAsync()
    {
        var welt = await Herkunftswelt.AnlegenAsync();
        var zuordnungswelt = new Zuordnungswelt(welt);
        Assert.That(await zuordnungswelt.Remotes.AnlegenAsync(Gitnas, 1, Herkunftswelt.Jetzt), Is.EqualTo(Remoteausgang.Erfolg));
        Assert.That(await zuordnungswelt.Remotes.AnlegenAsync(Github, 1, Herkunftswelt.Jetzt), Is.EqualTo(Remoteausgang.Erfolg));
        return zuordnungswelt;
    }

    public ZuordnungenSetzen Setzen(ZuordnungRepository? repository = null) => new(repository ?? new ZuordnungRepository(Verbindung), Logger.None);

    public async Task<Zuordnungsergebnis> SetzeAsync(string anwendung, params Zuordnungseingabe[] liste) =>
        await Setzen().SetzeAsync(Welt.Superadmin, anwendung, liste);

    public static Zuordnungseingabe Eintrag(string remote, string pfad, bool klonenVon) => new(remote, pfad, klonenVon);

    public async Task<string[]> GespeicherteAsync() =>
        [.. await LiesZeilenAsync("SELECT CONCAT(a.Kuerzel, '>', r.Kuerzel, ':', z.Pfad, ':', z.KlonenVon) FROM dbo.AnwendungRemote z "
            + "JOIN dbo.Anwendung a ON a.Id = z.AnwendungId JOIN dbo.GitRemote r ON r.Id = z.RemoteId ORDER BY a.Kuerzel, r.Kuerzel;")];

    public async Task<IReadOnlyList<string>> LiesZeilenAsync(string sql)
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await using var leser = await befehl.ExecuteReaderAsync();
        var zeilen = new List<string>();
        while (await leser.ReadAsync())
        {
            zeilen.Add(leser.GetString(0));
        }

        return zeilen;
    }

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
