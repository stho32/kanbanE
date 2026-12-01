using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public class ZertifikatserneuerungTests
{
    private static readonly DateTimeOffset Ausstellzeit = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Serverablauf = Ausstellzeit.AddYears(1);
    private static readonly DateTimeOffset CaAblauf = Ausstellzeit.AddYears(10);

    [TestCase(29, Ausstellart.NurServer, "läuft in 29 Tagen ab")]
    [TestCase(30, Ausstellart.Keine, "passen zum Rechner")]
    [TestCase(31, Ausstellart.Keine, "passen zum Rechner")]
    [TestCase(-7, Ausstellart.NurServer, "abgelaufen")]
    public void Wenn_die_Restfrist_beim_Start_erreicht_ist_dann_wird_das_Blatt_unter_derselben_CA_erneuert(
        int resttage, Ausstellart art, string grund)
    {
        using var szenario = new Zertifikatsordner(Ausstellzeit);
        var jetzt = Serverablauf.AddDays(-resttage);

        PruefeSicherstellenUndZweitenStart(szenario, jetzt, art, grund);
    }

    [Test]
    public void Wenn_das_Blatt_noch_nicht_gueltig_ist_dann_heilt_der_Start_den_Bestand_einmal()
    {
        using var szenario = new Zertifikatsordner(new DateTimeOffset(2027, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var jetzt = new DateTimeOffset(2027, 5, 20, 12, 0, 0, TimeSpan.Zero);

        PruefeSicherstellenUndZweitenStart(szenario, jetzt, Ausstellart.NurServer, "noch nicht gültig");
    }

    [TestCase(3)]
    [TestCase(-3654)]
    public void Wenn_die_CA_nicht_gueltig_ist_dann_ist_der_Start_ohne_Dateiaenderung_verweigert(int tageNachCaAblauf)
    {
        using var szenario = new Zertifikatsordner(Ausstellzeit);
        var vorher = szenario.Dateien();

        var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(() => szenario.Starte(CaAblauf.AddDays(tageNachCaAblauf)));
        var ausgang = Startausgang.Abbilden(fehler);

        Assert.That(ausgang.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(ausgang.Zeile, Does.Contain("2036-11-28"));
        Assert.That(szenario.Dateien(), Is.EqualTo(vorher));
    }

    private static void PruefeSicherstellenUndZweitenStart(Zertifikatsordner szenario, DateTimeOffset jetzt, Ausstellart art, string grund)
    {
        var vorher = szenario.Dateien();

        var ergebnis = szenario.Starte(jetzt);
        var nachher = szenario.Dateien();

        Assert.That(ergebnis.Ausgestellt, Is.EqualTo(art));
        Assert.That(ergebnis.Grund, Does.Contain(grund));
        Assert.That(ergebnis.CaAblauf, Is.EqualTo(CaAblauf));
        Assert.That(nachher.Take(2), Is.EqualTo(vorher.Take(2)));
        PruefeKette(nachher[2], vorher[0], jetzt);
        if (art == Ausstellart.NurServer)
        {
            Assert.That(ergebnis.AlterServerablauf, Is.EqualTo(szenario.Blattablauf));
            Assert.That(ergebnis.Serverablauf, Is.EqualTo(jetzt.AddYears(1)));
            Assert.That(ergebnis.Server.ZertifikatPem, Is.EqualTo(nachher[2]));
            Assert.That(nachher[2], Is.Not.EqualTo(vorher[2]));
            Assert.That(nachher[3] != vorher[3], Is.True, "Server-Schlüsselpaar erneuert");
        }
        else
        {
            Assert.That(ergebnis.Serverablauf, Is.EqualTo(szenario.Blattablauf));
            Assert.That(nachher, Is.EqualTo(vorher));
        }

        var zweiterStart = szenario.Starte(jetzt);

        Assert.That(zweiterStart.Ausgestellt, Is.EqualTo(Ausstellart.Keine));
        Assert.That(szenario.Dateien(), Is.EqualTo(nachher));
    }

    private static void PruefeKette(string serverPem, string caPem, DateTimeOffset jetzt)
    {
        using var server = X509Certificate2.CreateFromPem(serverPem);
        using var ca = X509Certificate2.CreateFromPem(caPem);
        using var kette = new X509Chain();
        kette.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kette.ChainPolicy.CustomTrustStore.Add(ca);
        kette.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        kette.ChainPolicy.VerificationTime = jetzt.UtcDateTime;
        Assert.That(kette.Build(server), Is.True);
    }

    private sealed class Zertifikatsordner : IDisposable
    {
        private readonly DirectoryInfo _ordner = Directory.CreateTempSubdirectory("kanbanE-Test-Erneuerung-");
        private readonly GestellteNetzwerkschnittstellen _schnittstellen = new("127.0.0.1");

        public Zertifikatsordner(DateTimeOffset blattAusstellzeit)
        {
            try
            {
                var aussteller = new Zertifikatsaussteller();
                var ca = aussteller.StelleZertifizierungsstelleAus("nuc5", Ausstellzeit);
                var sanListe = SanListeBilden.Aus("nuc5", "::", _schnittstellen.LiesAdressen());
                var server = aussteller.StelleServerzertifikatAus(ca, sanListe, blattAusstellzeit);
                new Zertifikatsablage(_ordner.FullName).SchreibeNeu(ca, server);
                Blattablauf = blattAusstellzeit.AddYears(1);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public DateTimeOffset Blattablauf { get; }
        public SichergestellteZertifikate Starte(DateTimeOffset jetzt) =>
            new ZertifikateSicherstellen(new Zertifikatsablage(_ordner.FullName), _schnittstellen).Sicherstellen("nuc5", "::", jetzt);
        public string[] Dateien() =>
            new[] { "ca.pem", "ca.key", "server.pem", "server.key" }.Select(name => File.ReadAllText(Path.Combine(_ordner.FullName, name))).ToArray();
        public void Dispose() => _ordner.Delete(recursive: true);
    }
}
