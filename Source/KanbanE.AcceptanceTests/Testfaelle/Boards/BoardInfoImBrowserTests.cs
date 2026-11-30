using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardInfoImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_Info_bearbeitet_dann_bleibt_der_gerenderte_Stand_nach_dem_Neuladen()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.SetzeTextAsync("### Credits\n\n[Limits](https://example.org/limits)");
        await mi.Boardinfo.ZeigtUeberschriftUndLinkAsync("Credits", "Limits");
        await mi.NeuLadenAsync();
        await mi.Boardinfo.ZeigtUeberschriftUndLinkAsync("Credits", "Limits");
    }

    [Test]
    public async Task Wenn_ein_Skript_Info_aktualisiert_dann_liest_die_offene_Sicht_nach_ohne_neu_zu_laden()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "strom.geoeffnet"), Is.True);
        var client = await board.MiAsync();
        var gesetzt = await board.WennInfoGesetztWirdAsync(client, """{"text":"### Stand für die Wand"}""");
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        await mi.Boardinfo.ZeigtUeberschriftAsync("Stand für die Wand");
    }

    [Test]
    public async Task Wenn_ein_Speichern_abgewiesen_wird_dann_bleiben_Entwurf_und_Meldung_nach_dem_Einblenden()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        foreach (var weg in Enum.GetValues<Infoschliessweg>())
        foreach (var ausgang in Enum.GetValues<Infospeicherausgang>())
        {
            await mi.Boardinfo.SpeichereUndBlendeZwischenzeitlichAusAsync("Entwurf 😀", weg, ausgang);
        }
    }

    [Test]
    public async Task Wenn_der_Info_Text_von_ausserhalb_kommt_dann_bleibt_er_Text_mit_einem_erlaubten_Link()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var client = await board.MiAsync();
        var gesetzt = await board.WennInfoGesetztWirdAsync(client, """
            {"text":"<script>window.__infoProbe = 1</script>\n![Bild](https://example.org/p.png)\n[Intern](/api/boards) [Doku](https://example.org/doku)"}
            """);
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.ZeigtNurErlaubtenLinkAsync();
    }
}
