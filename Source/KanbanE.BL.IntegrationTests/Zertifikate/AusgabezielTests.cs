using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public sealed class AusgabezielTests
{
    [TestCase("zertifikate/ca.key", "liegt im Zertifikatsordner")]
    [TestCase("zertifikate/neu.pem", "liegt im Zertifikatsordner")]
    [TestCase("zertifikate/../zertifikate/ca.key", "liegt im Zertifikatsordner")]
    [TestCase("export", "ist ein Verzeichnis")]
    [TestCase("fehlt/ausgabe.pem", "Zielordner fehlt")]
    [TestCase("", "Zieldatei fehlt")]
    public void Wenn_das_Ausgabeziel_unzulaessig_ist_dann_wird_es_mit_Grund_abgelehnt(string datei, string grund)
    {
        using var bestand = new StammzertifikatTestbestand();
        Directory.CreateDirectory(bestand.Ablage.Ordner);
        Directory.CreateDirectory(Path.Combine(bestand.Ordner, "export"));
        var ziel = datei;
        if (datei.Length > 0)
        {
            ziel = Path.Combine(bestand.Ordner, datei);
        }

        var fehler = Assert.Throws<StartVerweigertException>(() => Ausgabeziel.Pruefe(ziel, bestand.Ablage.Ordner));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain(grund));
    }

    [Test]
    public void Wenn_das_Ziel_relativ_im_Zertifikatsordner_liegt_dann_wird_es_abgelehnt()
    {
        using var bestand = new StammzertifikatTestbestand();
        var relativ = Path.GetRelativePath(Environment.CurrentDirectory, bestand.CaSchluessel);

        var fehler = Assert.Throws<StartVerweigertException>(() => Ausgabeziel.Pruefe(relativ, bestand.Ablage.Ordner));

        Assert.That(fehler?.Message, Does.Contain("liegt im Zertifikatsordner"));
    }

    [Test]
    public void Wenn_der_Nachbarordner_nur_denselben_Namensanfang_hat_dann_ist_das_Ziel_erlaubt()
    {
        using var bestand = new StammzertifikatTestbestand();
        var nachbar = Directory.CreateDirectory(bestand.Ablage.Ordner + "-export");
        var datei = Path.Combine(nachbar.FullName, "ca.pem");
        var relativ = Path.GetRelativePath(Environment.CurrentDirectory, datei);

        var ziel = Ausgabeziel.Pruefe(relativ, bestand.Ablage.Ordner);

        Assert.That(ziel.Pfad, Is.EqualTo(datei));
    }

    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_ein_Zielordner_auf_den_Zertifikatsordner_verweist_dann_ist_auch_eine_neue_Datei_unzulaessig()
    {
        using var bestand = new StammzertifikatTestbestand();
        Directory.CreateDirectory(bestand.Ablage.Ordner);
        var aliasOrdner = Path.Combine(bestand.Ordner, "verweis");
        Directory.CreateSymbolicLink(aliasOrdner, bestand.Ablage.Ordner);
        var ziel = Path.Combine(aliasOrdner, "neu.pem");

        var fehler = Assert.Throws<StartVerweigertException>(() => Ausgabeziel.Pruefe(ziel, bestand.Ablage.Ordner));

        Assert.That(fehler?.Message, Does.Contain("liegt im Zertifikatsordner"));
        Assert.That(bestand.DateienImZertifikatsordner(), Is.Empty);
    }

    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_ein_Verweis_erst_nach_einem_Elternschritt_im_Zertifikatsordner_landet_dann_ist_das_Ziel_unzulaessig()
    {
        using var bestand = new StammzertifikatTestbestand();
        Directory.CreateDirectory(bestand.Ablage.Ordner);
        var nebenordner = Directory.CreateDirectory(Path.Combine(bestand.Ordner, "nebenordner"));
        var umweg = Directory.CreateDirectory(Path.Combine(bestand.Ordner, "umweg"));
        Directory.CreateSymbolicLink(Path.Combine(umweg.FullName, "zwischenstation"), nebenordner.FullName);
        var aliasOrdner = Path.Combine(bestand.Ordner, "verweis");
        Directory.CreateSymbolicLink(aliasOrdner, "umweg/zwischenstation/../zertifikate");
        Assert.That(Directory.Exists(aliasOrdner), Is.True, "Der Verweis muss tatsächlich auf einen Ordner zeigen.");
        var ziel = Path.Combine(aliasOrdner, "neu.pem");

        var fehler = Assert.Throws<StartVerweigertException>(() => Ausgabeziel.Pruefe(ziel, bestand.Ablage.Ordner));

        Assert.That(fehler?.Message, Does.Contain("liegt im Zertifikatsordner"));
        Assert.That(bestand.DateienImZertifikatsordner(), Is.Empty);
    }
}
