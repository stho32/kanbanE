using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public sealed class StammzertifikatAusgebenInteractorTests
{
    [TestCase(2026, false)]
    [TestCase(2026, true)]
    [TestCase(2016, false)]
    public void Wenn_ein_Bestand_vorliegt_dann_wird_nur_das_Stammzertifikat_wiederholbar_ausgegeben(int jahr, bool mitSchluessel)
    {
        using var bestand = new StammzertifikatTestbestand();
        File.WriteAllText(bestand.Konfiguration, """{"adresse":"127.0.0.1"}""");
        var ca = bestand.StelleCaAus(jahr, mitSchluessel);
        using var x509 = X509Certificate2.CreateFromPem(ca.ZertifikatPem);
        var fingerabdruck = BitConverter.ToString(SHA256.HashData(x509.RawData)).Replace('-', ':');
        var ablauf = new DateTimeOffset(jahr + 10, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var dateienVorher = bestand.DateienImZertifikatsordner();
        Assert.That(File.Exists(bestand.Ziel), Is.False);

        var ausgabe = StammzertifikatAusgebenInteractor.GibAus(["--konfiguration", bestand.Konfiguration], bestand.Ziel);
        var ersteAusgabe = File.ReadAllText(bestand.Ziel);
        var wiederholung = StammzertifikatAusgebenInteractor.GibAus(["--konfiguration", bestand.Konfiguration], bestand.Ziel);

        Assert.That(ausgabe.Pfad, Is.EqualTo(bestand.Ziel));
        Assert.That(ausgabe.Fingerabdruck, Is.EqualTo(fingerabdruck));
        Assert.That(ausgabe.Ablauf, Is.EqualTo(ablauf));
        Assert.That(ersteAusgabe.Equals(ca.ZertifikatPem, StringComparison.Ordinal), Is.True, "Nur das ursprüngliche Zertifikat ist öffentlich.");
        Assert.That(File.ReadAllText(bestand.Ziel).Equals(ersteAusgabe, StringComparison.Ordinal), Is.True);
        Assert.That(wiederholung, Is.EqualTo(ausgabe));
        Assert.That(bestand.DateienImZertifikatsordner(), Is.EqualTo(dateienVorher));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Wenn_kein_lesbares_Stammzertifikat_vorliegt_dann_entsteht_keine_Zieldatei(bool mitDefektemPem)
    {
        using var bestand = new StammzertifikatTestbestand();
        const string eingabe = "kein zertifikat";
        if (mitDefektemPem)
        {
            Directory.CreateDirectory(bestand.Ablage.Ordner);
            File.WriteAllText(bestand.CaPem, eingabe);
        }
        var dateienVorher = bestand.DateienImZertifikatsordner();

        var fehler = Assert.Catch<StartVerweigertException>(
            () => StammzertifikatAusgebenInteractor.GibAus(["--konfiguration", bestand.Konfiguration], bestand.Ziel));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain(bestand.Ablage.Ordner).And.Not.Contain(eingabe));
        Assert.That(File.Exists(bestand.Ziel), Is.False);
        Assert.That(Directory.Exists(bestand.Ablage.Ordner), Is.EqualTo(mitDefektemPem));
        Assert.That(bestand.DateienImZertifikatsordner(), Is.EqualTo(dateienVorher));
    }

    [Test]
    public void Wenn_ca_key_als_Ziel_genannt_wird_dann_bleiben_die_Dateien_unveraendert()
    {
        using var bestand = new StammzertifikatTestbestand();
        bestand.StelleCaAus(2026);

        PruefeVerweigertesZiel(bestand, bestand.CaSchluessel);
    }

    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_das_Ziel_auf_ca_key_verweist_dann_bleiben_die_Dateien_unveraendert()
    {
        using var bestand = new StammzertifikatTestbestand();
        bestand.StelleCaAus(2026);
        File.CreateSymbolicLink(bestand.Ziel, bestand.CaSchluessel);

        PruefeVerweigertesZiel(bestand, bestand.Ziel);
    }

    private static void PruefeVerweigertesZiel(StammzertifikatTestbestand bestand, string ziel)
    {
        var vorherSchluessel = File.ReadAllBytes(bestand.CaSchluessel);
        var vorherZertifikat = File.ReadAllBytes(bestand.CaPem);
        var vorherDateien = bestand.DateienImZertifikatsordner();
        var vorherZieldateien = Directory.GetFileSystemEntries(bestand.Ordner);

        var fehler = Assert.Throws<StartVerweigertException>(
            () => StammzertifikatAusgebenInteractor.GibAus(["--konfiguration", bestand.Konfiguration], ziel));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain("liegt im Zertifikatsordner"));
        Assert.That(File.ReadAllBytes(bestand.CaSchluessel).SequenceEqual(vorherSchluessel), Is.True, "Der CA-Schlüssel bleibt unverändert.");
        Assert.That(File.ReadAllBytes(bestand.CaPem), Is.EqualTo(vorherZertifikat));
        Assert.That(bestand.DateienImZertifikatsordner(), Is.EqualTo(vorherDateien));
        Assert.That(Directory.GetFileSystemEntries(bestand.Ordner), Is.EquivalentTo(vorherZieldateien));
        string? erwarteterVerweis = null;
        var zielIstVerweis = ziel == bestand.Ziel;
        if (zielIstVerweis)
        {
            erwarteterVerweis = bestand.CaSchluessel;
        }
        Assert.That(new FileInfo(ziel).LinkTarget, Is.EqualTo(erwarteterVerweis));
    }
}
