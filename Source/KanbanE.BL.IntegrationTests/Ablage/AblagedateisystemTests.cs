using KanbanE.BL.Ablage;

namespace KanbanE.BL.IntegrationTests.Ablage;

public sealed class AblagedateisystemTests
{
    [Test]
    public void ProbeLaesstVerzeichnisinhaltUnveraendert()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbane-ablage-");
        try
        {
            var datei = Path.Combine(wurzel.FullName, "bestand");
            File.WriteAllText(datei, "Bestand");
            var system = new Ablagedateisystem();

            Assert.That(system.Schreibprobe(wurzel.FullName, default), Is.True);
            Assert.That(Directory.GetFileSystemEntries(wurzel.FullName), Is.EqualTo(new[] { datei }));
            Assert.That(File.ReadAllText(datei), Is.EqualTo("Bestand"));
            Assert.That(system.Art(datei), Is.EqualTo(Ablageort.Datei));
            Assert.That(system.Art(Path.Combine(wurzel.FullName, "fehlt")), Is.EqualTo(Ablageort.Fehlt));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void VorhandenerProbenameBleibtUnberuehrt()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbane-ablage-");
        try
        {
            var bestand = Path.Combine(wurzel.FullName, "bestand");
            File.WriteAllText(bestand, "Bestand");
            Assert.That(new Ablagedateisystem(() => "bestand").Schreibprobe(wurzel.FullName, default), Is.False);
            Assert.That(File.ReadAllText(bestand), Is.EqualTo("Bestand"));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    [Platform(Exclude = "Win")]
    public void LoestVerweiseAuchInElternordnernAuf()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbane-ablage-");
        try
        {
            var ziel = wurzel.CreateSubdirectory("ziel/unter").FullName;
            var verweis = Path.Combine(wurzel.FullName, "verweis");
            Directory.CreateSymbolicLink(verweis, "ziel");
            var system = new Ablagedateisystem();
            Assert.That(system.LoeseVerweiseAuf(Path.Combine(verweis, "unter")), Is.EqualTo(ziel));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }
}
