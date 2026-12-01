using KanbanE.BL.Ablage;

namespace KanbanE.BL.Tests.Ablage;

public sealed class AblagepfadTests
{
    [TestCase("")]
    [TestCase("relativ/ordner")]
    [TestCase("~/x")]
    [TestCase("./x")]
    [TestCase(" /srv/ablage")]
    [TestCase("/srv/ablage ")]
    public void WeistUngueltigeFormAb(string pfad)
    {
        Assert.That(Ablagepfad.Normalisiere(pfad, windows: false), Is.Null);
    }

    [Test]
    public void WeistUnsichtbareZeichenAnJederPositionAb()
    {
        foreach (var zeichen in "\n\r\t\0\u001B\u202E\u200B\uFEFF\u2028\u2029\uD83D")
        {
            foreach (var pfad in new[] { $"{zeichen}/srv/ablage", $"/srv/{zeichen}ablage", $"/srv/ablage{zeichen}" })
            {
                Assert.That(Ablagepfad.Normalisiere(pfad, windows: false), Is.Null);
            }
        }
    }

    [Test]
    public void NormalisiertUndBegrenztDieLaenge()
    {
        var grenzpfad = "/" + new string('a', 999);
        Assert.Multiple(() =>
        {
            Assert.That(Ablagepfad.Normalisiere("/srv//a/.././b/", windows: false), Is.EqualTo("/srv/b"));
            Assert.That(Ablagepfad.Normalisiere(grenzpfad, windows: false), Is.EqualTo(grenzpfad));
            Assert.That(Ablagepfad.Normalisiere(grenzpfad + "a", windows: false), Is.Null);
        });
    }

    [TestCase(@"\\.\C:\x")]
    [TestCase(@"\\?\C:\x")]
    [TestCase(@"\??\C:\x")]
    [TestCase(@"\\.\GLOBALROOT\x")]
    [TestCase("//?/C:/x")]
    [TestCase("C:x")]
    [TestCase(@"\x")]
    [TestCase(@"C:\k\zertifikate::$INDEX_ALLOCATION")]
    [TestCase(@"C:\k\zertifikate:strom")]
    [TestCase(@"C:\ablage\NUL")]
    public void WeistUngueltigeWindowsPfadeAb(string pfad)
    {
        Assert.That(Ablagepfad.Normalisiere(pfad, windows: true), Is.Null);
    }
}
