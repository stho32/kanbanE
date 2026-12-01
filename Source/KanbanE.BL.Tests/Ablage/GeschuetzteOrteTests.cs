using KanbanE.BL.Ablage;

namespace KanbanE.BL.Tests.Ablage;

public sealed class GeschuetzteOrteTests
{
    [Test]
    public void VergleichtGanzePfadteileInBeidenRichtungen()
    {
        var orte = new GeschuetzteOrte(false, ["/srv/k/zertifikate", "/var/log/kanbane"],
            ["/srv/k/kanbane.json", "/opt/kanbane/programm"], ["/etc", "/proc", "/usr", "/run", "/dev"]);

        foreach (var verboten in new[] { "/", "/srv", "/srv/k", "/srv/k/zertifikate", "/srv/k/zertifikate/unter",
                     "/var/log", "/var/log/kanbane", "/var/log/kanbane/x", "/opt", "/opt/kanbane",
                     "/opt/kanbane/programm", "/etc", "/etc/kanbane", "/proc/self", "/usr/local", "/run", "/dev/shm" })
        {
            foreach (var variante in new[] { verboten, verboten + "/", verboten.Replace("/", "//"), verboten + "/./", verboten + "/x/.." })
            {
                Assert.That(orte.Erlaubt(Ablagepfad.Normalisiere(variante, false)!), Is.False, variante);
            }
        }

        foreach (var erlaubt in new[] { "/srv/k/zertifikate-alt", "/srv/k/zertifikatex", "/var/log/kanbane-alt", "/tmp/ablage" })
        {
            Assert.That(orte.Erlaubt(erlaubt), Is.True, erlaubt);
        }
    }

    [TestCase(@"C:\K\ZERTIFIKATE")]
    [TestCase(@"c:\k\zertifikate")]
    [TestCase(@"C:\k\zertifikate.")]
    [TestCase(@"C:\k\zertifikate \")]
    [TestCase("C:/k/zertifikate")]
    [TestCase(@"c:\WINDOWS")]
    [TestCase(@"C:\PROGRAM FILES")]
    public void VergleichtWindowsSchreibweisen(string pfad)
    {
        var orte = new GeschuetzteOrte(true, [@"C:\k\zertifikate"], [], [@"C:\Windows", @"C:\Program Files"]);
        Assert.That(orte.Erlaubt(Ablagepfad.Normalisiere(pfad, true)!), Is.False);
        Assert.That(orte.Erlaubt(@"C:\k\zertifikate-alt"), Is.True);
    }
}
