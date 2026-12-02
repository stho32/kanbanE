using KanbanE.BL.Ablage;

namespace KanbanE.BL.Tests.Ablage;

public sealed class OrdnerbezugTests
{
    [TestCase("/srv/a", "/srv/a", Ordnerlage.Gleich)]
    [TestCase("/srv/a/", "/srv/a", Ordnerlage.Gleich)]
    [TestCase("/srv/a//", "/srv/a", Ordnerlage.Gleich)]
    [TestCase("/srv/a/b", "/srv/a", Ordnerlage.Ineinander)]
    [TestCase("/srv/a", "/srv/a/b", Ordnerlage.Ineinander)]
    [TestCase("/srv", "/srv/a", Ordnerlage.Ineinander)]
    [TestCase("/", "/srv/a", Ordnerlage.Ineinander)]
    [TestCase("/srv/ab", "/srv/a", Ordnerlage.Getrennt)]
    [TestCase("/srv/a", "/srv/ab", Ordnerlage.Getrennt)]
    [TestCase("/srv/a-neu", "/srv/a", Ordnerlage.Getrennt)]
    [TestCase("/srv/bb", "/srv/b", Ordnerlage.Getrennt)]
    [TestCase("/srv/A", "/srv/a", Ordnerlage.Getrennt)]
    [TestCase("/srv/A/x", "/srv/a", Ordnerlage.Getrennt)]
    public void Wenn_unix_pfade_verglichen_werden_dann_zaehlen_ganze_pfadteile_mit_gross_und_kleinschreibung(string neu, string bekannt, Ordnerlage lage)
    {
        Assert.That(Ordnerbezug.Vergleiche(neu, bekannt, windows: false), Is.EqualTo(lage));
    }

    [TestCase(@"c:\w\a", @"C:\W\A", Ordnerlage.Gleich)]
    [TestCase(@"C:\W\a\", @"C:\W\A", Ordnerlage.Gleich)]
    [TestCase(@"C:\w\a.", @"C:\W\A", Ordnerlage.Gleich)]
    [TestCase(@"C:/w/a", @"C:\W\A", Ordnerlage.Gleich)]
    [TestCase(@"C:\w\A\x", @"C:\W\A", Ordnerlage.Ineinander)]
    [TestCase(@"C:\w", @"C:\W\A", Ordnerlage.Ineinander)]
    [TestCase(@"C:\w\AB", @"C:\W\A", Ordnerlage.Getrennt)]
    [TestCase(@"D:\w\a", @"C:\W\A", Ordnerlage.Getrennt)]
    [TestCase(@"c:\w\b", @"C:\W\B", Ordnerlage.Gleich)]
    public void Wenn_windows_pfade_verglichen_werden_dann_ohne_gross_und_kleinschreibung_und_ganze_pfadteile(string neu, string bekannt, Ordnerlage lage)
    {
        Assert.That(Ordnerbezug.Vergleiche(neu, bekannt, windows: true), Is.EqualTo(lage));
    }
}
