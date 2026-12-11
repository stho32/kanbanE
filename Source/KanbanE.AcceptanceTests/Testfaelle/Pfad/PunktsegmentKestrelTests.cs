using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.BL.Pfad;

namespace KanbanE.AcceptanceTests.Testfaelle.Pfadproben;

// R00118 K7: die Rohprobe am echten Kestrel. Die Sperre muss mindestens so viel treffen, wie Kestrel auflöst, und nichts darüber hinaus.
[TestFixture]
[Category("Akzeptanz")]
[Category("I0244")]
public class PunktsegmentKestrelTests
{
    [Test]
    public async Task Wenn_kestrel_ein_rohziel_mit_punktform_empfaengt_dann_loest_es_das_segment_auf_und_die_regel_trifft_es()
    {
        await using var kestrel = await Kestrelaufloesung.StarteAsync();
        var befunde = new List<string>();
        foreach (var form in FalscheMethode.Punktformen)
        {
            var rohziel = $"/a/b/{form}/c";
            var istEinPunkt = form.Replace("%2e", ".").Replace("%2E", ".") == ".";
            var erwartet = "/a/c";
            if (istEinPunkt)
            {
                erwartet = "/a/b/c";
            }

            var aufloesung = await kestrel.FrageAsync(rohziel);
            if (aufloesung.Rohziel != rohziel || aufloesung.Pfad != erwartet)
            {
                befunde.Add($"{rohziel}: Kestrel gibt RawTarget {aufloesung.Rohziel} und Path {aufloesung.Pfad}, erwartet {rohziel} und {erwartet} (ADR-0079 „Erprobt“)");
            }

            if (!Punktsegmente.EnthaeltEines(rohziel))
            {
                befunde.Add($"{rohziel}: Kestrel löst es auf, die Regel trifft es nicht");
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [TestCase("/a/..;/b", "/a/..;/b")]
    [TestCase("/a/.../b", "/a/.../b")]
    [TestCase("/a/%252e%252e/b", "/a/%2e%2e/b")]
    [TestCase("/a/%2e%2e%2f/b", "/a/..%2f/b")]
    [TestCase("/a/%2%65%2e/b", "/a/%2e./b")]
    [TestCase("/a/.a/b", "/a/.a/b")]
    [TestCase("/a/a../b", "/a/a../b")]
    [TestCase("/a//b", "/a//b")]
    [TestCase("/a/..#f", "/a/..#f")]
    [TestCase("/a/..%3f", "/a/..?")]
    [TestCase("/a/%2e%2e%20/b", "/a/.. /b")]
    [TestCase("/a/%C0%AE%C0%AE/b", "/a/%C0%AE%C0%AE/b")]
    public async Task Wenn_kestrel_eine_scheinform_empfaengt_dann_loest_es_nichts_auf_und_die_regel_trifft_sie_nicht(string rohziel, string erwarteterPfad)
    {
        await using var kestrel = await Kestrelaufloesung.StarteAsync();

        var aufloesung = await kestrel.FrageAsync(rohziel);

        Assert.That(aufloesung.Pfad, Is.EqualTo(erwarteterPfad), $"Kestrel löst {rohziel} anders auf als ADR-0079 „Erprobt“");
        Assert.That(Punktsegmente.EnthaeltEines(rohziel), Is.False, rohziel);
    }

    [Test]
    public async Task Wenn_kestrel_ein_ziel_ueber_der_wurzel_aufloest_dann_trifft_die_regel_es_auch()
    {
        await using var kestrel = await Kestrelaufloesung.StarteAsync();
        foreach (var rohziel in new[] { "/..", "/%2e%2e/%2e%2e/api/x", "/.", "/x/%2e%2e/api/boards/e" })
        {
            var aufloesung = await kestrel.FrageAsync(rohziel);

            Assert.That(aufloesung.Rohziel, Is.EqualTo(rohziel));
            Assert.That(aufloesung.Pfad, Is.Not.EqualTo(rohziel), $"Kestrel löst {rohziel} auf");
            Assert.That(Punktsegmente.EnthaeltEines(rohziel), Is.True, rohziel);
        }
    }
}
