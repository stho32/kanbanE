using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoarduebersichtApiTests
{
    [Test]
    public async Task K0_Mira_erhaelt_ihre_Boards_als_JSON_statt_der_Startseite()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await new BoarduebersichtApi(welt).PruefeEinstiegAsync();
    }

    [Test]
    public async Task Die_Boarduebersicht_wahrt_den_Vertrag_fuer_Sicht()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync("Debug");
        await new BoarduebersichtApi(welt).PruefeSichtAsync();
    }

    [Test]
    public async Task Die_Boarduebersicht_wahrt_den_Vertrag_fuer_Zugang()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync("Debug");
        await new BoarduebersichtApi(welt).PruefeZugangAsync();
    }

    [Test]
    public async Task Die_Boarduebersicht_wahrt_den_Vertrag_fuer_Form()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync("Debug");
        await new BoarduebersichtApi(welt).PruefeFormAsync();
    }

    [Test]
    public async Task Die_Boarduebersicht_wahrt_den_Vertrag_fuer_Protokoll()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync("Debug");
        await new BoarduebersichtApi(welt).PruefeProtokollAsync();
    }

    [Test]
    public async Task F1_Auch_bei_langem_Fremdtext_bleibt_die_Antwort_begrenzt()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await new BoarduebersichtApi(welt).PruefeGroesseAsync();
    }
}
