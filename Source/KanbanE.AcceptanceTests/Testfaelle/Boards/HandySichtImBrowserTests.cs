using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class HandySichtImBrowserTests
{
    [TestCase(320)]
    [TestCase(360)]
    [TestCase(599)]
    [TestCase(600)]
    [TestCase(1280)]
    public async Task Wenn_Das_Board_Offen_Ist_Dann_Passt_Die_Bahn_Zur_Breite(int breite)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", breite);

        await seite.HandySicht.PruefeBahnbreiteAsync(breite);
    }

    [Test]
    public async Task Wenn_Tom_Wischt_Dann_Rastet_Die_Naechste_Spalte_Ein()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);

        await seite.HandySicht.WischeNachLinksAsync();

        await seite.HandySicht.IstEingerastetAsync(1);
    }

    [Test]
    public async Task Wenn_Tom_Per_Tastatur_Eine_Spalte_Waehlt_Dann_Folgen_Reihe_Ansage_Und_Fokus()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        foreach (var titel in new[] { "Karte 1", "Karte 2", "Karte 3" })
        {
            await welt.GegebenKarteAsync("In Arbeit", titel);
        }

        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", 320);
        await seite.HandySicht.WaehleZweiteSpalteMitTastaturAsync();

        await seite.HandySicht.IstEingerastetAsync(1);
        await seite.HandySicht.PruefeAnzeigeUndAnsageAsync("In Arbeit", 2, 4, "3 Karten");
    }

    [TestCase(320)]
    [TestCase(360)]
    public async Task Wenn_Tom_Eine_Karte_Ueber_Den_Rand_Zieht_Dann_Rastet_Die_Zielspalte_Ein(int breite)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        const string karte = "Login reparieren";
        await welt.GegebenKarteAsync("Zu erledigen", karte);
        await using var seite = await welt.WennEntwicklungOeffnetAsync("tk", breite);

        await seite.HandySicht.PruefeBahnbreiteAsync(breite);
        await seite.Boardsicht.ZieheAmRechtenRandBisErledigtAsync(karte, breite, zielspalte: 3);

        await seite.HandySicht.IstEingerastetAsync(3);
    }

    [Test]
    public async Task Wenn_Mira_Das_Handyboard_Sieht_Dann_Meldet_Der_Waechter_Keine_Verstoesse()
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        await welt.GegebenVierSpaltenAsync();
        await welt.GegebenKarteAsync("Zu erledigen", new string('W', 200));
        await using var seite = await welt.WennEntwicklungOeffnetAsync("mi", 320);

        await seite.HandySicht.PruefeSichtAsync();
    }
}
