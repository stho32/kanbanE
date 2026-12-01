using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Lizenzen;

namespace KanbanE.AcceptanceTests.Testfaelle.Lizenzen;

[TestFixture]
[Category("Akzeptanz")]
public class LizenzinhaltTests
{
    [Test]
    public async Task Wenn_Lizenzhinweise_geoeffnet_werden_dann_sind_alle_ausgelieferten_Bestandteile_erfasst()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        await Lizenzhinweise.DannSindAlleBestandteileErfasstAsync(instanz);
    }
}
