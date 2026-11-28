using KanbanE.BL.Protokoll;
using KanbanE.BL.Start;

namespace KanbanE.BL.IntegrationTests.Protokoll;

[TestFixture]
public class ProtokollordnerTests
{
    private DirectoryInfo _wurzel = null!;

    [SetUp]
    public void LegeWurzelAn()
    {
        _wurzel = Directory.CreateTempSubdirectory("kanbanE-Protokollordner-");
    }

    [TearDown]
    public void RaeumeWurzelAuf()
    {
        _wurzel.Delete(recursive: true);
    }

    [Test]
    public void Wenn_der_ordner_fehlt_dann_wird_er_samt_zwischenordnern_angelegt_und_ist_beschreibbar()
    {
        var ordner = Path.Combine(_wurzel.FullName, "a", "b", "log");

        Protokollordner.Sicherstellen(ordner);

        Assert.That(Directory.Exists(ordner), Is.True);
        File.WriteAllText(Path.Combine(ordner, "danach.txt"), "ok");
        Assert.That(File.ReadAllText(Path.Combine(ordner, "danach.txt")), Is.EqualTo("ok"));
    }

    [Test]
    public void Wenn_der_ordner_besteht_dann_bleiben_seine_dateien_und_die_schreibprobe_hinterlaesst_nichts()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Directory.CreateDirectory(ordner);
        File.WriteAllText(Path.Combine(ordner, "kanbanE-20260101.json"), "alt");

        Protokollordner.Sicherstellen(ordner);

        var dateien = Directory.GetFileSystemEntries(ordner).Select(Path.GetFileName).ToArray();
        Assert.That(dateien, Is.EqualTo(new[] { "kanbanE-20260101.json" }));
        Assert.That(File.ReadAllText(Path.Combine(ordner, "kanbanE-20260101.json")), Is.EqualTo("alt"));
    }

    [Test]
    public void Wenn_der_ordner_unter_einer_vorhandenen_datei_liegt_dann_verweigert_der_start_mit_code_2_und_nennt_log_ordner()
    {
        var datei = Path.Combine(_wurzel.FullName, "datei.txt");
        File.WriteAllText(datei, "keine Ordner");
        var ordner = Path.Combine(datei, "log");

        var fehler = Assert.Throws<StartVerweigertException>(() => Protokollordner.Sicherstellen(ordner));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("log-ordner"));
        Assert.That(File.ReadAllText(datei), Is.EqualTo("keine Ordner"));
        Assert.That(File.Exists(datei), Is.True);
    }

    [Test]
    public void Wenn_der_ordner_selbst_eine_datei_ist_dann_verweigert_der_start_mit_code_2_und_nennt_log_ordner()
    {
        var datei = Path.Combine(_wurzel.FullName, "log");
        File.WriteAllText(datei, "bin ein Ordner? nein");

        var fehler = Assert.Throws<StartVerweigertException>(() => Protokollordner.Sicherstellen(datei));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("log-ordner"));
    }

    [Test]
    public void Wenn_der_ordner_nicht_beschreibbar_ist_dann_verweigert_der_start_ohne_den_ausnahmetext_zu_zeigen()
    {
        var ordner = Path.Combine(_wurzel.FullName, "gesperrt");
        Directory.CreateDirectory(ordner);
        File.SetUnixFileMode(ordner, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            var kannTrotzdemSchreiben = TryWrite(ordner);
            Assume.That(kannTrotzdemSchreiben, Is.False, "Dieser Benutzer darf in einen schreibgeschützten Ordner schreiben (root).");

            var fehler = Assert.Throws<StartVerweigertException>(() => Protokollordner.Sicherstellen(ordner));

            Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
            Assert.That(fehler.Message, Does.Contain("log-ordner").And.Not.Contain("Access to the path"));
        }
        finally
        {
            File.SetUnixFileMode(ordner, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Test]
    public void Wenn_die_tagesdatei_ein_verzeichnis_ist_dann_verweigert_der_start_und_nennt_log_ordner_samt_pfad()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Directory.CreateDirectory(Protokollordner.Tagesdatei(ordner, DateTime.Now));

        var fehler = Assert.Throws<StartVerweigertException>(() => Protokollordner.Sicherstellen(ordner));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("log-ordner").And.Contain(ordner));
    }

    [Test]
    public void Wenn_die_tagesdatei_schreibgeschuetzt_ist_dann_verweigert_der_start_und_ihre_zeilen_bleiben()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Directory.CreateDirectory(ordner);
        var tagesdatei = Protokollordner.Tagesdatei(ordner, DateTime.Now);
        File.WriteAllText(tagesdatei, "alt\n");
        File.SetUnixFileMode(tagesdatei, UnixFileMode.UserRead);
        try
        {
            Assume.That(TryWrite(tagesdatei), Is.False, "Dieser Benutzer darf in eine schreibgeschützte Datei schreiben (root).");

            var fehler = Assert.Throws<StartVerweigertException>(() => Protokollordner.Sicherstellen(ordner));

            Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
            Assert.That(fehler.Message, Does.Contain("log-ordner").And.Contain(ordner));
            Assert.That(File.ReadAllText(tagesdatei), Is.EqualTo("alt\n"));
        }
        finally
        {
            File.SetUnixFileMode(tagesdatei, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    [Test]
    public void Wenn_die_tagesdatei_schreibbar_ist_dann_bleiben_ihre_zeilen_und_die_pruefung_haengt_nichts_an()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Directory.CreateDirectory(ordner);
        var tagesdatei = Protokollordner.Tagesdatei(ordner, DateTime.Now);
        File.WriteAllText(tagesdatei, "alt\n");

        Protokollordner.Sicherstellen(ordner);

        Assert.That(File.ReadAllText(tagesdatei), Is.EqualTo("alt\n"));
    }

    [Test]
    public void Wenn_der_ordner_nicht_beschreibbar_ist_aber_die_tagesdatei_schon_besteht_dann_verweigert_der_start_und_die_altzeile_bleibt()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Directory.CreateDirectory(ordner);
        var tagesdatei = Protokollordner.Tagesdatei(ordner, DateTime.Now);
        File.WriteAllText(tagesdatei, "alt\n");
        File.SetUnixFileMode(ordner, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Assume.That(TryWrite(ordner), Is.False, "Dieser Benutzer darf in einen schreibgeschützten Ordner schreiben (root).");

            var fehler = Assert.Throws<StartVerweigertException>(() => Protokollordner.Sicherstellen(ordner));

            Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
            Assert.That(fehler.Message, Does.Contain("log-ordner").And.Contain(ordner));
            Assert.That(File.ReadAllText(tagesdatei), Is.EqualTo("alt\n"));
        }
        finally
        {
            File.SetUnixFileMode(ordner, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static bool TryWrite(string ordner)
    {
        try
        {
            var istDatei = File.Exists(ordner);
            if (istDatei)
            {
                using var datei = new FileStream(ordner, FileMode.Append, FileAccess.Write);
                return true;
            }

            File.WriteAllText(Path.Combine(ordner, "probe.tmp"), "x");
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
