using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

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

    public static async Task<Stammzertifikatausgabe> GegebenEineGestarteteInstanz(string? logStufe = null)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        Stammzertifikatausgabe? ausgabe = null;
        try
        {
            var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logStufe: logStufe);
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

    private Testinstanz LaufendeInstanz => _instanz ?? throw new InvalidOperationException("Keine laufende Instanz.");

    public async Task GegebenDerEinrichtungsschritt(string schritt)
    {
        var beginntMitSuperadmin = schritt is "ablage" or "abgeschlossen";
        if (beginntMitSuperadmin)
        {
            var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(LaufendeInstanz);
            if (schritt == "abgeschlossen")
            {
                await EingerichteteInstanz.LegeAblageFestAsync(LaufendeInstanz, cookie);
            }
        }
        Assert.That(await LaufendeInstanz.RufeEinrichtungszustandAsync(), Is.EqualTo(schritt));
    }

    public Task<byte[]> DateiDesBefehls() => _treiber.HoleDateiDesBefehlsAsync();

    public Task DannLaedtEinAnonymerClientDieselbeDatei(byte[] datei, bool mitAnderemDateinamen = false) =>
        _treiber.PruefeAnonymenAbrufAsync(LaufendeInstanz, datei, mitAnderemDateinamen);

    public Task DannIstDerAbrufNurBeiDebugProtokolliert(byte[] datei, bool debug) =>
        _treiber.PruefeProtokolliertenErfolgAsync(LaufendeInstanz, datei, debug);

    public void GegebenEinSchluesselblockImZertifikat()
    {
        const string schluesselblock = "-----BEGIN PRIVATE KEY-----\nVGVzdGRhdGVu\n-----END PRIVATE KEY-----";
        File.AppendAllText(_konfiguration.Stammzertifikat, "\n" + schluesselblock);
        Assert.That(File.ReadAllText(_konfiguration.Stammzertifikat), Does.Contain(schluesselblock));
    }

    public void WennDasZertifikatNichtMehrLesbarIst(bool defekt)
    {
        if (defekt)
        {
            File.WriteAllText(_konfiguration.Stammzertifikat, "kein zertifikat");
            return;
        }

        File.Delete(_konfiguration.Stammzertifikat);
    }

    public Task DannWirdDerDownloadOhneInternaAbgewiesen() => _treiber.PruefeAblehnungAsync(LaufendeInstanz);

    public Task DannGelingtKeinSchreibenderAbruf() => _treiber.PruefeNurLesemethodeAsync(LaufendeInstanz);

    public Task DannIstDerDownloadAlsAnonymBeschrieben() => _treiber.PruefeAnonymeBeschreibungAsync(LaufendeInstanz);

    public async Task DannLaedtDerBrowserDieselbeDatei(string zustand, byte[] datei)
    {
        await using var seite = await LaufendeInstanz.StarteAnmeldeseiteAsync();
        await seite.PruefeZertifikatdownloadAsync(zustand, datei);
    }

    public async Task DannBleibtBeimFehlendenZertifikatDieAnmeldungStehen()
    {
        await using var seite = await LaufendeInstanz.StarteAnmeldeseiteAsync();
        await seite.PruefeFehlgeschlagenenZertifikatdownloadAsync(
            () => WennDasZertifikatNichtMehrLesbarIst(defekt: false),
            () => _treiber.WarteAufProtokollierteAbweisungAsync(LaufendeInstanz));
    }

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
