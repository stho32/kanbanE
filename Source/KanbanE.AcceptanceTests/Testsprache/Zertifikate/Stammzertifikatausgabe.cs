using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Zertifikate;

internal sealed class Stammzertifikatausgabe : IAsyncDisposable
{
    private readonly Testkonfiguration _konfiguration;
    private readonly StammzertifikatTreiber _treiber;
    private Testdatenbank? _datenbank;
    private Testinstanz? _instanz;

    private Stammzertifikatausgabe(Testkonfiguration konfiguration)
    {
        _konfiguration = konfiguration;
        _treiber = new StammzertifikatTreiber(konfiguration);
    }

    public static async Task<Stammzertifikatausgabe> GegebenEineGestarteteInstanz()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        Stammzertifikatausgabe? ausgabe = null;
        try
        {
            var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
            ausgabe = new Stammzertifikatausgabe(konfiguration) { _datenbank = datenbank };
            ausgabe._instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            return ausgabe;
        }
        catch
        {
            if (ausgabe is null)
            {
                await datenbank.DisposeAsync();
            }
            else
            {
                await ausgabe.DisposeAsync();
            }
            throw;
        }
    }

    public static Stammzertifikatausgabe GegebenEinLeererZertifikatsordner()
    {
        var konfiguration = Testkonfiguration.Schreibe("", "127.0.0.1", null);
        File.WriteAllText(konfiguration.Pfad, """{"adresse":"127.0.0.1"}""");
        Directory.CreateDirectory(konfiguration.Zertifikatsordner);
        return new Stammzertifikatausgabe(konfiguration);
    }

    public static async Task<Stammzertifikatausgabe> GegebenEinBestandOhneStartkonfiguration()
    {
        await using var bestand = await GegebenEineGestarteteInstanz();
        var ausgabe = GegebenEinLeererZertifikatsordner();
        try
        {
            foreach (var datei in Directory.EnumerateFiles(bestand._konfiguration.Zertifikatsordner))
            {
                File.Copy(datei, Path.Combine(ausgabe._konfiguration.Zertifikatsordner, Path.GetFileName(datei)));
            }
            return ausgabe;
        }
        catch
        {
            await ausgabe.DisposeAsync();
            throw;
        }
    }

    public Task WennDerBetreiberDasStammzertifikatHolt() => _treiber.PruefeAusgabeAsync();

    public Task DannVertrautEinClientDerInstanzMitDerDatei()
    {
        if (_instanz is null)
        {
            throw new InvalidOperationException("Keine laufende Instanz.");
        }
        return _treiber.PruefeVertrauenAsync(_instanz.Adresse);
    }

    public Task DannMussDieInstanzZuerstStarten() => _treiber.PruefeFehlendenBestandAsync();

    public Task DannWirdDerUngueltigeBefehlVerweigert(bool doppelt) => _treiber.PruefeUngueltigenBefehlAsync(doppelt);

    public async ValueTask DisposeAsync()
    {
        if (_instanz is not null)
        {
            await _instanz.DisposeAsync();
        }
        await _konfiguration.DisposeAsync();
        if (_datenbank is not null)
        {
            await _datenbank.DisposeAsync();
        }
    }
}
