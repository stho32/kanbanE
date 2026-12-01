using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public sealed class StammzertifikatdateiTests
{
    [TestCase(true)]
    [TestCase(false)]
    public void Wenn_das_Stammzertifikat_geschrieben_wird_dann_bleibt_nur_die_oeffentlich_lesbare_Zieldatei(bool zielBesteht)
    {
        using var bestand = new StammzertifikatTestbestand();
        var ca = bestand.StelleCaAus(2026);
        var ziel = Ausgabeziel.Pruefe(bestand.Ziel, bestand.Ablage.Ordner);
        if (zielBesteht)
        {
            File.WriteAllText(ziel.Pfad, "vorheriger Inhalt");
        }
        var stammzertifikat = Stammzertifikat.Bilde(ca.ZertifikatPem);

        Stammzertifikatdatei.Schreibe(ziel, stammzertifikat);

        Assert.That(File.ReadAllBytes(ziel.Pfad), Is.EqualTo(File.ReadAllBytes(bestand.CaPem)));
        Assert.That(Directory.GetFiles(bestand.Ordner), Is.EqualTo(new[] { ziel.Pfad }));
        if (OperatingSystem.IsLinux())
        {
            var rechte = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
            Assert.That(File.GetUnixFileMode(ziel.Pfad), Is.EqualTo(rechte));
        }
    }

    [Test]
    public void Wenn_das_Umbenennen_scheitert_dann_bleibt_keine_Zwischendatei()
    {
        using var bestand = new StammzertifikatTestbestand();
        var ca = bestand.StelleCaAus(2026);
        var ziel = Ausgabeziel.Pruefe(bestand.Ziel, bestand.Ablage.Ordner);
        Directory.CreateDirectory(ziel.Pfad);
        var vorher = Path.Combine(ziel.Pfad, "bestehende-datei");
        File.WriteAllText(vorher, "unverändert");
        var stammzertifikat = Stammzertifikat.Bilde(ca.ZertifikatPem);

        var fehler = Assert.Throws<StartVerweigertException>(() => Stammzertifikatdatei.Schreibe(ziel, stammzertifikat));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(File.ReadAllText(vorher), Is.EqualTo("unverändert"));
        Assert.That(Directory.GetFiles(bestand.Ordner), Is.Empty);
    }

    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_der_Zielordner_nicht_beschreibbar_ist_dann_bleibt_die_Zieldatei_unveraendert()
    {
        using var bestand = new StammzertifikatTestbestand();
        var ca = bestand.StelleCaAus(2026);
        var ziel = Ausgabeziel.Pruefe(bestand.Ziel, bestand.Ablage.Ordner);
        File.WriteAllText(ziel.Pfad, "vorheriger Inhalt");
        var rechte = File.GetUnixFileMode(bestand.Ordner);
        var stammzertifikat = Stammzertifikat.Bilde(ca.ZertifikatPem);
        File.SetUnixFileMode(bestand.Ordner, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => File.WriteAllText(Path.Combine(bestand.Ordner, "probe"), "Probe"));

            var fehler = Assert.Throws<StartVerweigertException>(() => Stammzertifikatdatei.Schreibe(ziel, stammzertifikat));

            Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
            Assert.That(File.ReadAllText(ziel.Pfad), Is.EqualTo("vorheriger Inhalt"));
            Assert.That(Directory.GetFiles(bestand.Ordner), Is.EqualTo(new[] { ziel.Pfad }));
        }
        finally
        {
            File.SetUnixFileMode(bestand.Ordner, rechte);
        }
    }
}
