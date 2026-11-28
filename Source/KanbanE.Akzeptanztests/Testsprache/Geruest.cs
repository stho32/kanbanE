using System.Globalization;
using KanbanE.Akzeptanztests.Testumgebung;
using KanbanE.Datenzugriff.Migrationen;
using KanbanE.Testgemeinsam;

namespace KanbanE.Akzeptanztests.Testsprache;

internal sealed class Geruest : IAsyncDisposable
{
    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly int _portDerDatei;
    private Testinstanz? _instanz;

    private Geruest(Testdatenbank datenbank, Testkonfiguration konfiguration, int portDerDatei)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _portDerDatei = portDerDatei;
    }

    public string Datenbankname => _datenbank.Name;

    public string Verbindungszeichenfolge => _datenbank.Verbindungszeichenfolge;

    public static async Task<Geruest> GegebenEineLeereTestdatenbankUndEinFreierPort()
    {
        return await BildeAsync(FreierPort.Ermittle());
    }

    public static async Task<Geruest> GegebenEineLeereTestdatenbankUndEineKonfigurationsdateiMitPort(int port)
    {
        return await BildeAsync(port);
    }

    public async Task<Testinstanz> WennDasProgrammStartet()
    {
        _instanz = await Testinstanz.StarteAsync(_konfiguration, $"http://127.0.0.1:{_portDerDatei}", null, null);
        return _instanz;
    }

    public async Task<Testinstanz> WennDasProgrammMitRelativerKonfigurationStartet()
    {
        var relativerPfad = Path.GetFileName(_konfiguration.Pfad);
        _instanz = await Testinstanz.StarteAsync(_konfiguration, $"http://127.0.0.1:{_portDerDatei}", null, null, relativerPfad);
        return _instanz;
    }

    public async Task<Testinstanz> WennDasProgrammMitUmgebungUndArgumentStartet(int? portAusUmgebung, int? portAusArgument)
    {
        var umgebung = new Dictionary<string, string>();
        if (portAusUmgebung is not null)
        {
            umgebung["KANBANE_PORT"] = portAusUmgebung.Value.ToString(CultureInfo.InvariantCulture);
        }

        var argumente = new List<string>();
        if (portAusArgument is not null)
        {
            argumente.Add("--port");
            argumente.Add(portAusArgument.Value.ToString(CultureInfo.InvariantCulture));
        }

        var wirksamerPort = portAusArgument ?? portAusUmgebung ?? _portDerDatei;
        _instanz = await Testinstanz.StarteAsync(_konfiguration, $"http://127.0.0.1:{wirksamerPort}", umgebung, argumente);
        return _instanz;
    }

    public async Task<Journalzeilen> LiesJournalAsync()
    {
        var zeilen = await Journalleser.LiesAsync(_datenbank.Verbindungszeichenfolge);
        return new Journalzeilen(zeilen);
    }

    public async Task BeendeDasProgrammAsync()
    {
        if (_instanz is null)
        {
            return;
        }

        await _instanz.DisposeAsync();
        _instanz = null;
    }

    public async ValueTask DisposeAsync()
    {
        await BeendeDasProgrammAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }

    private static async Task<Geruest> BildeAsync(int port)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.Schreibe(datenbank.Verbindungszeichenfolge, "127.0.0.1", port);
        return new Geruest(datenbank, konfiguration, port);
    }
}
