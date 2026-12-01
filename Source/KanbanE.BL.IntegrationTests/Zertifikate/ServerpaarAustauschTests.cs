using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public class ServerpaarAustauschTests
{
    [TestCase("server.pem")]
    [TestCase("server.key")]
    public void Wenn_eine_Serverdatei_nicht_lesbar_ist_dann_wird_nur_der_Server_erneuert(string datei)
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Austausch-");
        try
        {
            var jetzt = new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
            var ablage = new Zertifikatsablage(wurzel.FullName);
            var interactor = new ZertifikateSicherstellen(ablage, new GestellteNetzwerkschnittstellen("127.0.0.1"));
            var vorher = interactor.Sicherstellen("nuc5", "::", jetzt);
            var caVorher = LiesCaDateien(wurzel.FullName);
            File.SetUnixFileMode(Path.Combine(wurzel.FullName, datei), UnixFileMode.None);

            var ergebnis = interactor.Sicherstellen("nuc5", "::", jetzt);

            Assert.That(ergebnis.Ausgestellt, Is.EqualTo(Ausstellart.NurServer));
            Assert.That(ergebnis.Server.ZertifikatPem, Is.Not.EqualTo(vorher.Server.ZertifikatPem));
            Assert.That(LiesCaDateien(wurzel.FullName), Is.EqualTo(caVorher));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_der_Tausch_nach_der_ersten_Umbenennung_abbricht_dann_heilt_der_naechste_Start_das_Serverpaar()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Austausch-");
        try
        {
            PruefeAbbruchUndNeustart(wurzel.FullName);
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    private static void PruefeAbbruchUndNeustart(string ordner)
    {
        var jetzt = new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
        var schnittstellen = new GestellteNetzwerkschnittstellen("127.0.0.1");
        var ablage = new Zertifikatsablage(ordner);
        var vorher = new ZertifikateSicherstellen(ablage, schnittstellen).Sicherstellen("nuc5", "::", jetzt);
        var caVorher = LiesCaDateien(ordner);
        var bestand = ablage.Lies();
        using var blatt = X509Certificate2.CreateFromPem(vorher.Server.ZertifikatPem);
        var sanListe = SanListe.AusZertifikat(blatt);
        var ca = new Zertifizierungsstelle(bestand.CaZertifikatPem!, bestand.CaSchluesselPem!);
        var neu = new Zertifikatsaussteller().StelleServerzertifikatAus(ca, sanListe, jetzt);

        Assert.Throws<ZertifikateNichtVerfuegbarException>(() => ablage.ErsetzeServer(neu, () => throw new IOException("Abbruch beim Tausch")));

        var halb = ablage.Lies();
        Assert.That(string.Equals(halb.ServerSchluesselPem, neu.SchluesselPem, StringComparison.Ordinal), Is.True, "neuer Schlüssel");
        Assert.That(halb.ServerZertifikatPem, Is.EqualTo(vorher.Server.ZertifikatPem));
        Assert.That(LiesCaDateien(ordner), Is.EqualTo(caVorher));
        Assert.That(Ausstellbedarf.Bestimme(halb, sanListe, jetzt).Grund, Is.EqualTo("server.pem passt nicht zu server.key"));
        Assert.That(Directory.EnumerateFiles(ordner, "*.neu"), Is.Empty);

        var geheilt = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), schnittstellen).Sicherstellen("nuc5", "::", jetzt);

        Assert.That(geheilt.Ausgestellt, Is.EqualTo(Ausstellart.NurServer));
        Assert.That(geheilt.Server.ZertifikatPem, Is.Not.EqualTo(vorher.Server.ZertifikatPem));
        Assert.That(LiesCaDateien(ordner), Is.EqualTo(caVorher));
        var nachher = ablage.Lies();
        Assert.That(Ausstellbedarf.Bestimme(nachher, sanListe, jetzt).Art, Is.EqualTo(Ausstellart.Keine));
        if (!OperatingSystem.IsWindows())
        {
            Assert.That((int)File.GetUnixFileMode(Path.Combine(ordner, "server.key")), Is.EqualTo(0x180));
            Assert.That((int)File.GetUnixFileMode(Path.Combine(ordner, "server.pem")), Is.EqualTo(0x1A4));
        }
    }

    private static byte[][] LiesCaDateien(string ordner) =>
        [File.ReadAllBytes(Path.Combine(ordner, "ca.pem")), File.ReadAllBytes(Path.Combine(ordner, "ca.key"))];
}
