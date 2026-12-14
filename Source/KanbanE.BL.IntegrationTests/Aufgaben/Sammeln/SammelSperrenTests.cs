using System.Data.SqlTypes;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Sammelwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

[TestFixture]
// B1470 (Angriffsmatrix I0036 H1/H2, M11/M12): die Sperranweisung hält genau eine Zeilensperre je genannter Aufgabe — nie die Tabelle, nie Nachbarn. Der erste Entwurf mit
// Join auf die Klasse las die ganze Tabelle mit U-Sperren (gemessen: 2002 Sperren für 1 Id) und hielt einen anderen Schreiber auf.
public sealed class SammelSperrenTests
{
    [TestCase(1)]
    [TestCase(10)]
    [TestCase(1000)]
    [TestCase(2001)]
    public async Task H2_Wenn_n_Aufgaben_gesperrt_werden_dann_haelt_der_Aufruf_genau_n_Zeilensperren_und_nichts_sonst(int anzahl)
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2001);
        var ids = a.Take(anzahl).OrderBy(k => new SqlGuid(k)).ToArray();
        var gehalten = 0;
        await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, v => v.InTransaktionAsync(async tx =>
        {
            await new AufgabenRepository().SperreStaendeAsync(tx, ids, default);
            gehalten = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM sys.dm_tran_locks WHERE resource_database_id = DB_ID() AND resource_type = 'KEY' AND request_mode = 'U' AND request_session_id <> @@SPID;");
            return 0;
        }, default), default);
        TestContext.Out.WriteLine($"MASS H2 {anzahl} Ids: {gehalten} U-Sperren (Tabelle hat 2002 Zeilen)");
        Assert.That(gehalten, Is.EqualTo(anzahl));
    }
}
