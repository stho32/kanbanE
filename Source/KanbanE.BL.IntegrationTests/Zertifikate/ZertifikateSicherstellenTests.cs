using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public class ZertifikateSicherstellenTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 9, 30, 0, TimeSpan.Zero);
    private static readonly string[] Dateinamen = ["ca.key", "ca.pem", "server.key", "server.pem"];

    [Test]
    [Category("I0002")]
    public void Wenn_die_erste_Zertifizierungsstelle_nicht_ausgestellt_werden_kann_dann_wird_der_Start_mit_Code_zwei_verweigert()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Sicherstellen-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            var sicherstellen = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1"));

            var fehler = Assert.Catch(() => sicherstellen.Sicherstellen("kaputt, kein-Attribut", "127.0.0.1", Jetzt));
            var ausgang = Startausgang.Abbilden(fehler);

            Assert.That((int)ausgang.Code, Is.EqualTo(2));
            Assert.That(fehler.InnerException, Is.TypeOf<CryptographicException>());
            Assert.That(ausgang.Zeile, Does.Contain(ordner).And.Contain("ausgestellt"));
            Assert.That(Directory.Exists(ordner), Is.False);
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_der_ordner_leer_ist_dann_liegen_danach_vier_dateien_und_das_geladene_serverzertifikat_besteht_gegen_ca_pem()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Sicherstellen-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            var sicherstellen = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1", "192.168.178.65"));

            var ergebnis = sicherstellen.Sicherstellen("nuc5", "::", Jetzt);

            using var server = X509Certificate2.CreateFromPem(ergebnis.Server.ZertifikatPem, ergebnis.Server.SchluesselPem);
            Assert.That(ergebnis.Ausgestellt, Is.EqualTo(Ausstellart.ZertifizierungsstelleUndServer));
            Assert.That(VorhandeneDateien(ordner), Is.EqualTo(Dateinamen));
            Assert.That(ergebnis.Server.ZertifikatPem, Is.EqualTo(File.ReadAllText(Path.Combine(ordner, "server.pem"))));
            Assert.That(BestehtGegen(server, Path.Combine(ordner, "ca.pem")), Is.True);
            Assert.That(SanListe.AusZertifikat(server), Is.EqualTo(new SanListe(["nuc5"], Ip("127.0.0.1", "::1", "192.168.178.65"))));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_ein_zweiter_lauf_mit_unveraenderten_adressen_folgt_dann_bleiben_alle_dateien_byte_gleich()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Sicherstellen-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            var schnittstellen = new GestellteNetzwerkschnittstellen("127.0.0.1", "192.168.178.65");
            new ZertifikateSicherstellen(new Zertifikatsablage(ordner), schnittstellen).Sicherstellen("nuc5", "::", Jetzt);
            var vorher = Dateinamen.Select(name => File.ReadAllBytes(Path.Combine(ordner, name))).ToList();

            var ergebnis = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), schnittstellen).Sicherstellen("nuc5", "::", Jetzt.AddDays(1));

            var nachher = Dateinamen.Select(name => File.ReadAllBytes(Path.Combine(ordner, name))).ToList();
            Assert.That(ergebnis.Ausgestellt, Is.EqualTo(Ausstellart.Keine));
            Assert.That(nachher, Is.EqualTo(vorher));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_der_rechner_eine_zusaetzliche_adresse_traegt_dann_bleibt_die_zertifizierungsstelle_und_der_neue_server_nennt_die_adresse()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Sicherstellen-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1", "192.168.178.65")).Sicherstellen("nuc5", "::", Jetzt);
            var caVorher = File.ReadAllBytes(Path.Combine(ordner, "ca.pem"));
            var caSchluesselVorher = File.ReadAllBytes(Path.Combine(ordner, "ca.key"));
            var serverVorher = File.ReadAllBytes(Path.Combine(ordner, "server.pem"));

            var ergebnis = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1", "192.168.178.65", "192.168.178.70"))
                .Sicherstellen("nuc5", "::", Jetzt.AddDays(1));

            using var server = X509Certificate2.CreateFromPem(ergebnis.Server.ZertifikatPem);
            Assert.That(ergebnis.Ausgestellt, Is.EqualTo(Ausstellart.NurServer));
            Assert.That(File.ReadAllBytes(Path.Combine(ordner, "ca.pem")), Is.EqualTo(caVorher));
            Assert.That(File.ReadAllBytes(Path.Combine(ordner, "ca.key")), Is.EqualTo(caSchluesselVorher));
            Assert.That(File.ReadAllBytes(Path.Combine(ordner, "server.pem")), Is.Not.EqualTo(serverVorher));
            Assert.That(SanListe.AusZertifikat(server), Is.EqualTo(new SanListe(["nuc5"], Ip("127.0.0.1", "::1", "192.168.178.65", "192.168.178.70"))));
            Assert.That(BestehtGegen(server, Path.Combine(ordner, "ca.pem")), Is.True);
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_das_stammzertifikat_ohne_schluessel_liegt_dann_meldet_sicherstellen_ordner_und_grund_und_schreibt_nichts()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Sicherstellen-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            var stelle = new Zertifikatsaussteller().StelleZertifizierungsstelleAus("nuc5", Jetzt);
            Directory.CreateDirectory(ordner);
            File.WriteAllText(Path.Combine(ordner, "ca.pem"), stelle.ZertifikatPem);
            var sicherstellen = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1"));

            var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(() => sicherstellen.Sicherstellen("nuc5", "::", Jetzt));

            Assert.That(fehler!.Message, Does.Contain(ordner).And.Contain("ca.key"));
            Assert.That(VorhandeneDateien(ordner), Is.EqualTo(new[] { "ca.pem" }));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_der_schluessel_der_zertifizierungsstelle_unbrauchbar_ist_und_ein_neuer_server_noetig_ist_dann_meldet_sicherstellen_ordner_und_grund()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Sicherstellen-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "zertifikate");
            new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1")).Sicherstellen("nuc5", "::", Jetzt);
            File.WriteAllText(Path.Combine(ordner, "ca.key"), "-----BEGIN PRIVATE KEY-----\nkaputt\n-----END PRIVATE KEY-----\n");
            var serverVorher = File.ReadAllBytes(Path.Combine(ordner, "server.pem"));
            var sicherstellen = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1", "192.168.178.70"));

            var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(() => sicherstellen.Sicherstellen("nuc5", "::", Jetzt));

            Assert.That(fehler!.Message, Does.Contain(ordner).And.Contain("ca.key"));
            Assert.That(File.ReadAllBytes(Path.Combine(ordner, "server.pem")), Is.EqualTo(serverVorher));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void Wenn_der_schluessel_der_zertifizierungsstelle_nicht_lesbar_ist_dann_meldet_sicherstellen_ordner_und_grund()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Test-Sicherstellen-");
        var ordner = Path.Combine(wurzel.FullName, "zertifikate");
        var caSchluessel = Path.Combine(ordner, "ca.key");
        try
        {
            new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1")).Sicherstellen("nuc5", "::", Jetzt);
            File.SetUnixFileMode(caSchluessel, UnixFileMode.None);
            var sicherstellen = new ZertifikateSicherstellen(new Zertifikatsablage(ordner), new GestellteNetzwerkschnittstellen("127.0.0.1"));

            var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(() => sicherstellen.Sicherstellen("nuc5", "::", Jetzt));

            Assert.That(fehler!.Message, Does.Contain(ordner).And.Contain("nicht lesbar"));
        }
        finally
        {
            File.SetUnixFileMode(caSchluessel, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            wurzel.Delete(recursive: true);
        }
    }

    private static bool BestehtGegen(X509Certificate2 server, string stammzertifikatPfad)
    {
        using var stammzertifikat = X509Certificate2.CreateFromPem(File.ReadAllText(stammzertifikatPfad));
        using var kette = new X509Chain();
        kette.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kette.ChainPolicy.CustomTrustStore.Add(stammzertifikat);
        kette.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        kette.ChainPolicy.VerificationTime = Jetzt.AddDays(2).UtcDateTime;
        return kette.Build(server);
    }

    private static string[] VorhandeneDateien(string ordner)
    {
        return Directory.GetFiles(ordner).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal).ToArray();
    }

    private static IPAddress[] Ip(params string[] adressen)
    {
        return adressen.Select(IPAddress.Parse).ToArray();
    }
}
