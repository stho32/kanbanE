using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Auslieferung;

namespace KanbanE.AcceptanceTests.Testfaelle.Auslieferung;

[TestFixture]
[Category("Akzeptanz")]
[Category("Auslieferung")]
public class AuslieferungTests
{
    [Test]
    public async Task Wenn_das_Programm_startet_dann_nennt_es_seine_Version_und_die_Einrichtung_ist_offen()
    {
        var version = AusgeliefertesProgramm.ErwarteteVersion();
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();

        var instanz = await geruest.WennDasProgrammStartet();

        await AusgeliefertesProgramm.DannNenntDieInstanzDieVersionAsync(instanz, version);
    }

    [Test]
    public async Task Wenn_die_Oberflaeche_gerufen_wird_dann_entspricht_sie_dem_Quelltext()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();

        var instanz = await geruest.WennDasProgrammStartet();

        await AusgeliefertesProgramm.DannKommtDieOberflaecheUnveraendertAsync(instanz);
    }
}
