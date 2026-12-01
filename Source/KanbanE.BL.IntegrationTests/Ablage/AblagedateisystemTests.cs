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
            if (!OperatingSystem.IsWindows())
            {
                var name = Path.Combine(wurzel.FullName, "verweis");
                foreach (var ziel in new[] { "bestand", "nicht-vorhanden" })
                {
                    File.CreateSymbolicLink(name, ziel);
                    Assert.That(new Ablagedateisystem(() => "verweis").Schreibprobe(wurzel.FullName, default), Is.False);
                    Assert.That(new FileInfo(name).LinkTarget, Is.EqualTo(ziel));
                    Assert.That(File.ReadAllText(bestand), Is.EqualTo("Bestand"));
                    File.Delete(name);
                }
            }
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

    [Test]
    [Platform(Exclude = "Win")]
    public async Task VerweiseAendernNichtWelcheOrdnerGeschuetztSind()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbane-ablage-");
        try
        {
            var echt = wurzel.CreateSubdirectory("echt");
            var gesperrt = echt.CreateSubdirectory("geschuetzt");
            gesperrt.CreateSubdirectory("unter");
            var frei = echt.CreateSubdirectory("geschuetzt-alt");
            var andererName = Path.Combine(wurzel.FullName, "anderer-name");
            Directory.CreateSymbolicLink(andererName, "echt");
            var umweg = Path.Combine(wurzel.FullName, "umweg");
            Directory.CreateSymbolicLink(umweg, Path.Combine(andererName, "geschuetzt"));
            var relativ = Path.Combine(wurzel.FullName, "relativ");
            Directory.CreateSymbolicLink(relativ, "echt/geschuetzt");
            var kette = Path.Combine(wurzel.FullName, "kette");
            Directory.CreateSymbolicLink(kette, "relativ");
            var mitte = Path.Combine(wurzel.FullName, "mitte");
            Directory.CreateSymbolicLink(mitte, echt.FullName);
            var daneben = echt.CreateSubdirectory("daneben");
            Directory.CreateSymbolicLink(Path.Combine(echt.FullName, "quer"), daneben.FullName);
            var zurWurzel = Path.Combine(wurzel.FullName, "wurzel");
            Directory.CreateSymbolicLink(zurWurzel, "/");
            var zumVorfahren = Path.Combine(wurzel.FullName, "vorfahre");
            Directory.CreateSymbolicLink(zumVorfahren, echt.FullName);
            var freiVerweis = Path.Combine(wurzel.FullName, "frei");
            Directory.CreateSymbolicLink(freiVerweis, frei.FullName);
            var anwenderpfad = Path.Combine(andererName, "geschuetzt");
            var orte = GeschuetzteOrte.AmStart(Path.Combine(andererName, "kanbane.json"),
                anwenderpfad, Path.Combine(andererName, "protokoll"));
            var pruefung = new Ablagepruefung(orte, new Ablagedateisystem(), TimeProvider.System);

            foreach (var pfad in new[] { echt.FullName, gesperrt.FullName, anwenderpfad, umweg, relativ, kette,
                         Path.Combine(mitte, "geschuetzt"), Path.Combine(mitte, "geschuetzt", "unter"),
                         Path.Combine(mitte, "quer", "..", "geschuetzt"), zurWurzel, zumVorfahren })
            {
                var abgewiesen = await pruefung.PruefeAsync(pfad, default);
                Assert.That(abgewiesen.Ausgang, Is.EqualTo(Ablageausgang.NichtErlaubt), pfad);
            }
            Assert.That((await pruefung.PruefeAsync(freiVerweis, default)).Pfad, Is.EqualTo(frei.FullName));
            Assert.That(frei.EnumerateFileSystemInfos(), Is.Empty);
            Assert.That(gesperrt.EnumerateFileSystemInfos().Select(ort => ort.Name), Is.EqualTo(new[] { "unter" }));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    [Platform(Exclude = "Win")]
    public async Task EinVorhandenerPfadMitTausendZeichenWirdAkzeptiert()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbane-ablage-");
        try
        {
            var ziel = wurzel;
            while (1000 - ziel.FullName.Length > 240)
            {
                ziel = ziel.CreateSubdirectory(new string('a', 200));
            }
            ziel = ziel.CreateSubdirectory(new string('b', 999 - ziel.FullName.Length));
            var pruefung = new Ablagepruefung(new GeschuetzteOrte(false, [], [], []), new Ablagedateisystem(), TimeProvider.System);

            Assert.That(ziel.FullName.Length, Is.EqualTo(1000));
            Assert.That((await pruefung.PruefeAsync(ziel.FullName, default)).Pfad, Is.EqualTo(ziel.FullName));
            Assert.That((await pruefung.PruefeAsync(ziel.FullName + "b", default)).Ausgang, Is.EqualTo(Ablageausgang.PfadUngueltig));
            Assert.That(ziel.EnumerateFileSystemInfos(), Is.Empty);
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    [Platform(Exclude = "Win")]
    public async Task VerweiskettenHabenEineFesteGrenze()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbane-ablage-");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(wurzel.FullName, "a"), "b");
            Directory.CreateSymbolicLink(Path.Combine(wurzel.FullName, "b"), "a");
            Directory.CreateSymbolicLink(Path.Combine(wurzel.FullName, "selbst"), "selbst");
            var ziel = wurzel.CreateSubdirectory("ziel");
            for (var index = 0; index <= 40; index++)
            {
                var unmittelbar = index == 0 ? ziel.Name : $"link-{index - 1}";
                Directory.CreateSymbolicLink(Path.Combine(wurzel.FullName, $"link-{index}"), unmittelbar);
            }
            var pruefung = new Ablagepruefung(new GeschuetzteOrte(false, [], [], []), new Ablagedateisystem(), TimeProvider.System);

            foreach (var name in new[] { "a", "selbst", "link-40" })
            {
                var ergebnis = await pruefung.PruefeAsync(Path.Combine(wurzel.FullName, name), default);
                Assert.That(ergebnis.Ausgang, Is.EqualTo(Ablageausgang.PfadUngueltig));
            }
            Assert.That((await pruefung.PruefeAsync(Path.Combine(wurzel.FullName, "link-39"), default)).Pfad, Is.EqualTo(ziel.FullName));
            Assert.That(ziel.EnumerateFileSystemInfos(), Is.Empty);
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    [Platform(Exclude = "Win")]
    public void NurLesbarerOrdnerWirdAbgewiesen()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        var wurzel = Directory.CreateTempSubdirectory("kanbane-ablage-");
        try
        {
            var nurLesbar = wurzel.CreateSubdirectory("nur-lesbar");
            var system = new Ablagedateisystem();
            Assert.That(system.Schreibprobe(wurzel.FullName, default), Is.True);
            File.SetUnixFileMode(nurLesbar.FullName, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                if (geteuid() == 0)
                {
                    Assert.Ignore("Wurzelrechte ignorieren Modus 0500.");
                }
                Assert.That(system.Schreibprobe(nurLesbar.FullName, default), Is.False);
                Assert.That(nurLesbar.EnumerateFileSystemInfos(), Is.Empty);
            }
            finally
            {
                File.SetUnixFileMode(nurLesbar.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [System.Runtime.InteropServices.DllImport("libc")]
    private static extern uint geteuid();
}
