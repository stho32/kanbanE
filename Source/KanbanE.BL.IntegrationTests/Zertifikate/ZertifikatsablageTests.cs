using System.Runtime.InteropServices;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public class ZertifikatsablageTests
{
    private const UnixFileMode Ordnerrechte = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode NurEigentuemer = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode FuerAlleLesbar = NurEigentuemer | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    [Test]
    public void Wenn_zertifizierungsstelle_und_server_neu_geschrieben_werden_dann_tragen_ordner_und_dateien_die_rechte_und_lesen_ergibt_dieselben_inhalte()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Ablage-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            var ablage = new Zertifikatsablage(ordner);

            ablage.SchreibeNeu(new Zertifizierungsstelle("ca-zertifikat", "ca-schluessel"), new Serverzertifikat("server-zertifikat", "server-schluessel"));
            var bestand = new Zertifikatsablage(ordner).Lies();

            Assert.That(File.GetUnixFileMode(ordner), Is.EqualTo(Ordnerrechte));
            Assert.That(File.GetUnixFileMode(Path.Combine(ordner, "ca.key")), Is.EqualTo(NurEigentuemer));
            Assert.That(File.GetUnixFileMode(Path.Combine(ordner, "server.key")), Is.EqualTo(NurEigentuemer));
            Assert.That(File.GetUnixFileMode(Path.Combine(ordner, "ca.pem")), Is.EqualTo(FuerAlleLesbar));
            Assert.That(File.GetUnixFileMode(Path.Combine(ordner, "server.pem")), Is.EqualTo(FuerAlleLesbar));
            Assert.That(Dateinamen(ordner), Is.EqualTo(new[] { "ca.key", "ca.pem", "server.key", "server.pem" }));
            Assert.That(bestand.CaZertifikatPem, Is.EqualTo("ca-zertifikat"));
            Assert.That(bestand.CaSchluesselPem, Is.EqualTo("ca-schluessel"));
            Assert.That(bestand.ServerZertifikatPem, Is.EqualTo("server-zertifikat"));
            Assert.That(bestand.ServerSchluesselPem, Is.EqualTo("server-schluessel"));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    [NonParallelizable] // Die umask ändert die Dateirechte für den ganzen Testprozess.
    public void Wenn_die_dateimaske_des_prozesses_alles_ausser_dem_eigentuemer_sperrt_dann_tragen_die_dateien_trotzdem_genau_ihre_rechte()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Ablage-");
        var bisherigeMaske = umask(0b000_111_111);
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");

            new Zertifikatsablage(ordner).SchreibeNeu(new Zertifizierungsstelle("ca-zertifikat", "ca-schluessel"), new Serverzertifikat("server-zertifikat", "server-schluessel"));

            Assert.That(File.GetUnixFileMode(ordner), Is.EqualTo(Ordnerrechte));
            Assert.That(File.GetUnixFileMode(Path.Combine(ordner, "ca.pem")), Is.EqualTo(FuerAlleLesbar));
            Assert.That(File.GetUnixFileMode(Path.Combine(ordner, "ca.key")), Is.EqualTo(NurEigentuemer));
        }
        finally
        {
            umask(bisherigeMaske);
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_nur_der_server_ersetzt_wird_dann_bleiben_die_dateien_der_zertifizierungsstelle_byte_gleich()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Ablage-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            var ablage = new Zertifikatsablage(ordner);
            ablage.SchreibeNeu(new Zertifizierungsstelle("ca-zertifikat", "ca-schluessel"), new Serverzertifikat("server-alt", "schluessel-alt"));
            var caVorher = File.ReadAllBytes(Path.Combine(ordner, "ca.key"));

            ablage.ErsetzeServer(new Serverzertifikat("server-neu", "schluessel-neu"));
            var bestand = ablage.Lies();

            Assert.That(File.ReadAllBytes(Path.Combine(ordner, "ca.key")), Is.EqualTo(caVorher));
            Assert.That(bestand.CaZertifikatPem, Is.EqualTo("ca-zertifikat"));
            Assert.That(bestand.ServerZertifikatPem, Is.EqualTo("server-neu"));
            Assert.That(bestand.ServerSchluesselPem, Is.EqualTo("schluessel-neu"));
            Assert.That(File.GetUnixFileMode(Path.Combine(ordner, "server.key")), Is.EqualTo(NurEigentuemer));
            Assert.That(Dateinamen(ordner), Is.EqualTo(new[] { "ca.key", "ca.pem", "server.key", "server.pem" }));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_die_ablage_zur_konfigurationsdatei_gebildet_wird_dann_liegt_der_ordner_zertifikate_daneben()
    {
        var ablage = Zertifikatsablage.NebenDerKonfiguration("/srv/kanbanE/kanbanE.json");

        Assert.That(ablage.Ordner, Is.EqualTo("/srv/kanbanE/zertifikate"));
    }

    [Test]
    public void Wenn_der_ordner_fehlt_dann_ist_der_bestand_leer()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Ablage-");
        try
        {
            var ablage = new Zertifikatsablage(Path.Combine(wurzel.FullName, "zertifikate"));

            var bestand = ablage.Lies();

            Assert.That(bestand.CaZertifikatPem, Is.Null);
            Assert.That(bestand.CaSchluesselPem, Is.Null);
            Assert.That(bestand.ServerZertifikatPem, Is.Null);
            Assert.That(bestand.ServerSchluesselPem, Is.Null);
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_der_ordner_nicht_beschreibbar_ist_dann_meldet_die_ablage_ordner_und_grund_und_hinterlaesst_keine_datei()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Ablage-");
        var ordner = Path.Combine(wurzel.FullName, "zertifikate");
        Directory.CreateDirectory(ordner, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            var ablage = new Zertifikatsablage(ordner);

            var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(
                () => ablage.SchreibeNeu(new Zertifizierungsstelle("ca-zertifikat", "ca-schluessel"), new Serverzertifikat("server-zertifikat", "server-schluessel")));

            Assert.That(fehler!.Message, Does.Contain(ordner));
            Assert.That(Dateinamen(ordner), Is.Empty);
        }
        finally
        {
            File.SetUnixFileMode(ordner, Ordnerrechte);
            wurzel.Delete(recursive: true);
        }
    }

    [DllImport("libc", SetLastError = false)]
    private static extern uint umask(uint maske);

    private static string[] Dateinamen(string ordner)
    {
        return Directory.GetFiles(ordner).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal).ToArray();
    }
}
