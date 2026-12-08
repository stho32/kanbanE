using System.Diagnostics;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00107 K0c (B1060): der Takt des offenen Stroms; die Zeiten prüfen den Takt, nicht die Genauigkeit der Uhr (Spanne um den Sollwert).
[TestFixture]
[Category("Akzeptanz")]
public sealed class HerzschlagImStromTests
{
    private const string Strom = "/api/ereignisse?board=entwicklung";

    [Test]
    public async Task Wenn_der_Start_keinen_Herzschlag_nennt_dann_kommt_der_erste_nicht_vor_15_und_spaetestens_nach_30_Sekunden()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        using var strom = await fall.Instanz.OeffneStromAsync(Strom, await fall.MiAsync(), null, 60);

        var uhr = Stopwatch.StartNew();
        var teil = await strom.LiesNaechstenAsync();
        uhr.Stop();

        Assert.That(teil?.Art, Is.EqualTo("herzschlag"));
        Assert.That(uhr.Elapsed.TotalSeconds, Is.InRange(15, 30));
    }

    [Test]
    public async Task Wenn_der_Herzschlag_eine_Sekunde_ist_dann_kommen_drei_Herzschlaege_und_auf_jeden_wird_gewartet()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(umgebung: Takt(1));
        using var strom = await fall.Instanz.OeffneStromAsync(Strom, await fall.MiAsync(), null, 30);

        var teile = new List<string?>();
        for (var nummer = 0; nummer < 3; nummer++)
        {
            teile.Add((await strom.LiesNaechstenAsync())?.Art);
        }

        Assert.That(teile, Is.EqualTo(new[] { "herzschlag", "herzschlag", "herzschlag" }));
    }

    [Test]
    public async Task Wenn_der_Herzschlag_dreissig_Sekunden_ist_dann_kommt_in_den_ersten_zehn_Sekunden_keiner()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(umgebung: Takt(30));
        using var strom = await fall.Instanz.OeffneStromAsync(Strom, await fall.MiAsync(), null, 60);

        var lesung = strom.LiesNaechstenAsync();
        var erster = await Task.WhenAny(lesung, Task.Delay(TimeSpan.FromSeconds(10)));

        Assert.That(erster, Is.Not.SameAs(lesung), "nach 10 Sekunden darf noch nichts angekommen sein");
        strom.Dispose();
        await lesung.ContinueWith(_ => { }, TaskScheduler.Default);
    }

    private static Dictionary<string, string> Takt(int sekunden) =>
        new() { ["KANBANE_HERZSCHLAG"] = sekunden.ToString(System.Globalization.CultureInfo.InvariantCulture) };
}
