using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public sealed class StammzertifikatTests
{
    [TestCase(2026, false)]
    [TestCase(2026, true)]
    [TestCase(2016, false)]
    public void Wenn_Pem_ein_Zertifikat_enthaelt_dann_liefert_es_nur_das_Zertifikat_mit_Fingerabdruck_und_Ablauf(int ausstelljahr, bool mitSchluessel)
    {
        var ausgestellt = new DateTimeOffset(ausstelljahr, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var bestand = new Zertifikatsaussteller().StelleZertifizierungsstelleAus("test", ausgestellt);
        var eingabe = bestand.ZertifikatPem;
        if (mitSchluessel)
        {
            eingabe += "\n" + bestand.SchluesselPem;
        }
        using var x509 = X509Certificate2.CreateFromPem(bestand.ZertifikatPem);
        var fingerabdruck = BitConverter.ToString(SHA256.HashData(x509.RawData)).Replace('-', ':');

        var stammzertifikat = Stammzertifikat.Bilde(eingabe);

        Assert.That(stammzertifikat.Pem.Equals(bestand.ZertifikatPem, StringComparison.Ordinal), Is.True, "Das PEM muss genau das öffentliche Zertifikat enthalten.");
        Assert.That(stammzertifikat.Fingerabdruck, Is.EqualTo(fingerabdruck));
        Assert.That(stammzertifikat.Ablauf, Is.EqualTo(ausgestellt.AddYears(10)));
    }

    [Test]
    public void Wenn_Pem_kein_Zertifikat_enthaelt_dann_wird_die_Eingabe_nicht_gemeldet()
    {
        const string eingabe = "kein zertifikat";

        var fehler = Assert.Throws<StartVerweigertException>(() => Stammzertifikat.Bilde(eingabe));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Not.Contain(eingabe));
    }
}
