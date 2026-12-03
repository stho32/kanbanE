using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.BL.Zertifikate;

namespace KanbanE.AcceptanceTests.Testsprache.Zertifikate;

internal sealed class NurHttps : IAsyncDisposable
{
    private const string UnerreichbareDatenbank = "Server=127.0.0.1,1;Database=kanbanE_Test_nie_angelegt;Integrated Security=false;Connect Timeout=1";

    private readonly Testdatenbank? _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private Testinstanz? _instanz;

    private NurHttps(Testdatenbank? datenbank, Testkonfiguration konfiguration)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
    }

    public int Port
    {
        get
        {
            if (_konfiguration.ReservierterPort is int port)
            {
                return port;
            }

            throw new InvalidOperationException("Der HTTPS-Test braucht einen reservierten Port.");
        }
    }

    public static async Task<NurHttps> GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        try
        {
            var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "::", out _);
            return new NurHttps(datenbank, konfiguration);
        }
        catch
        {
            await datenbank.DisposeAsync();
            throw;
        }
    }

    public static NurHttps GegebenEinNichtBeschreibbarerZertifikatsordner()
    {
        return MitVorbereitetenZertifikaten(ordner =>
            Directory.CreateDirectory(ordner.Zertifikatsordner, UnixFileMode.UserRead | UnixFileMode.UserExecute));
    }

    public static NurHttps GegebenEinZertifikatsordnerMitStammzertifikatOhneSchluessel()
    {
        return MitVorbereitetenZertifikaten(ordner =>
        {
            Directory.CreateDirectory(ordner.Zertifikatsordner, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            File.WriteAllText(ordner.Stammzertifikat, ErzeugeFremdesStammzertifikatPem());
        });
    }

    private static NurHttps MitVorbereitetenZertifikaten(Action<Testkonfiguration> vorbereiten)
    {
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(UnerreichbareDatenbank, "::", out _);
        try
        {
            vorbereiten(konfiguration);
            return new NurHttps(null, konfiguration);
        }
        catch
        {
            konfiguration.DisposeAsync().GetAwaiter().GetResult();
            throw;
        }
    }

    public Rechneradressen DerTestrechner()
    {
        return Rechneradressen.DesTestrechners();
    }

    public async Task<Testinstanz> WennKanbanEStartet()
    {
        return await WennKanbanEMitUmgebungStartet(null);
    }

    public async Task<Testinstanz> WennKanbanEMitUmgebungStartet(IReadOnlyDictionary<string, string>? umgebung)
    {
        _instanz = await Testinstanz.StarteAsync(_konfiguration, Port, umgebung, null);
        return _instanz;
    }

    public async Task<Startabbruch> WennKanbanEStartetUndAbbricht()
    {
        var dateienVorher = DateienImZertifikatsordner();
        var prozess = Programmprozess.Starte(_konfiguration, null, null, null);
        await using (prozess)
        {
            var portNahmVerbindungAn = false;
            while (!prozess.IstBeendet)
            {
                portNahmVerbindungAn = portNahmVerbindungAn || FreierPort.IstErreichbar(Port);
                await Task.Delay(20);
            }

            var exitCode = await prozess.WarteAufEndeAsync();
            portNahmVerbindungAn = portNahmVerbindungAn || FreierPort.IstErreichbar(Port);
            var dateienNachher = DateienImZertifikatsordner();
            return new Startabbruch(exitCode, prozess.Fehlerausgabe(), portNahmVerbindungAn, dateienVorher, dateienNachher);
        }
    }

    public async Task BeendeKanbanEAsync()
    {
        if (_instanz is null)
        {
            return;
        }

        await _instanz.DisposeAsync();
        _instanz = null;
    }

    public string Zertifikatsordner => _konfiguration.Zertifikatsordner;

    public void LegeBaldAblaufendesServerzertifikatBereit(bool vertauscheCaSchluessel)
    {
        var ausstellzeit = DateTimeOffset.UtcNow.AddDays(-340);
        var hostname = Environment.MachineName;
        var sanListe = SanListeBilden.Aus(hostname, "::", new Netzwerkschnittstellen().LiesAdressen());
        var aussteller = new Zertifikatsaussteller();
        var ca = aussteller.StelleZertifizierungsstelleAus(hostname, ausstellzeit);
        var server = aussteller.StelleServerzertifikatAus(ca, sanListe, ausstellzeit);
        if (vertauscheCaSchluessel)
        {
            var fremdeCa = aussteller.StelleZertifizierungsstelleAus(hostname, ausstellzeit);
            ca = new Zertifizierungsstelle(ca.ZertifikatPem, fremdeCa.SchluesselPem);
        }

        new Zertifikatsablage(Zertifikatsordner).SchreibeNeu(ca, server);
    }

    public static NurHttps GegebenVertauschterCASchluessel()
    {
        var instanz = MitVorbereitetenZertifikaten(_ => { });
        try
        {
            instanz.LegeBaldAblaufendesServerzertifikatBereit(vertauscheCaSchluessel: true);
            return instanz;
        }
        catch
        {
            instanz.DisposeAsync().GetAwaiter().GetResult();
            throw;
        }
    }

    public IReadOnlyList<string> DateienImZertifikatsordner()
    {
        var ordnerBesteht = Directory.Exists(_konfiguration.Zertifikatsordner);
        if (!ordnerBesteht)
        {
            return [];
        }

        return Directory.GetFiles(_konfiguration.Zertifikatsordner).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal).ToList();
    }

    public byte[] LiesZertifikatsdatei(string name)
    {
        return File.ReadAllBytes(Path.Combine(_konfiguration.Zertifikatsordner, name));
    }

    public IReadOnlyList<string> SchluesselzeilenAus(string name)
    {
        var zeilen = File.ReadAllLines(Path.Combine(_konfiguration.Zertifikatsordner, name));
        return zeilen.Where(zeile => !zeile.StartsWith("-----", StringComparison.Ordinal) && zeile.Length > 0).ToList();
    }

    public async ValueTask DisposeAsync()
    {
        await BeendeKanbanEAsync();
        await _konfiguration.DisposeAsync();
        if (_datenbank is not null)
        {
            await _datenbank.DisposeAsync();
        }
    }

    private static string ErzeugeFremdesStammzertifikatPem()
    {
        using var schluessel = RSA.Create(2048);
        var anfrage = new CertificateRequest("CN=Fremde Zertifizierungsstelle", schluessel, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        anfrage.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var zertifikat = anfrage.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        return zertifikat.ExportCertificatePem();
    }
}

internal sealed record Startabbruch(
    int ExitCode,
    IReadOnlyList<string> Fehlerzeilen,
    bool PortNahmVerbindungAn,
    IReadOnlyList<string> DateienVorher,
    IReadOnlyList<string> DateienNachher);
