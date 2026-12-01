namespace KanbanE.BL.IntegrationTests.Protokoll;

[TestFixture]
[NonParallelizable]
public sealed class SenkenuhrTests
{
    [Test]
    public void Wenn_die_Senkenuhr_freigegeben_wird_dann_folgt_sie_wieder_der_Systemuhr()
    {
        var gestern = DateTime.Today.AddDays(-1);
        using var protokoll = new Rotationsprotokoll();
        using (var uhr = Senkenuhr.Stelle(gestern))
        {
            protokoll.SchreibeEineZeile();
        }

        protokoll.SchreibeEineZeile();

        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(new[]
        {
            FormattableString.Invariant($"kanbanE-{gestern:yyyyMMdd}.json"),
            FormattableString.Invariant($"kanbanE-{DateTime.Today:yyyyMMdd}.json")
        }));
    }

    [Test]
    public void Wenn_der_Uhrtyp_fehlt_dann_nennt_der_Fehler_seinen_Namen()
    {
        var falscheAssembly = typeof(SenkenuhrTests).Assembly;

        var fehler = Assert.Throws<InvalidOperationException>(() => Senkenuhr.FindeUhr(falscheAssembly));

        Assert.That(fehler.Message, Does.Contain("Serilog.Sinks.File.Clock"));
    }
}
