using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class KarteBewegenTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_die_Ziehschwelle_erreicht_ist_dann_hebt_sich_die_Karte_bis_zum_Abbruch(bool mitTouch)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenKarteInSpalteAsync("Login reparieren", "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(mitTouch, false));

        await seite.Boardsicht.PruefeZiehschwelleAsync(mitTouch);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That((await board.KartenAsync("Zu erledigen")).Select(karte => karte.Titel), Is.EqualTo(new[] { "Login reparieren" }));
    }

    [TestCase(2, true)]
    [TestCase(2, false)]
    [TestCase(null, false)]
    public async Task Wenn_mi_eine_Karte_in_eine_andere_Spalte_legt_dann_bleibt_sie_dort_und_die_Historie_waechst_einmal(int? platz, bool imBrowser)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "Login reparieren";
        const string ziel = "In Arbeit";
        string[] anfang = ["Anmeldung prüfen", "Bericht schreiben", "Server warten"];
        foreach (var andereKarte in anfang.Reverse())
        {
            await board.GegebenKarteInSpalteAsync(andereKarte, ziel);
        }

        var karte = await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        Assert.That((await board.KartenAsync(ziel)).Select(eintrag => eintrag.Titel), Is.EqualTo(anfang));
        var bestandVorher = await board.BestandAsync();

        await board.WennMiKarteAnPlatzLegtAsync(karte, titel, platz, imBrowser);

        var erwartet = anfang.ToList();
        erwartet.Insert(platz.GetValueOrDefault(1) - 1, titel);
        Assert.That((await board.KartenAsync(ziel)).Select(eintrag => eintrag.Titel), Is.EqualTo(erwartet));
        Assert.That(await board.KartenAsync("Zu erledigen"), Is.Empty);
        var bestandNachher = await board.BestandAsync();
        Assert.That(bestandNachher[4], Is.EqualTo(bestandVorher[4] + 1), "genau ein Spaltenwechsel");
        Assert.That(bestandNachher[3], Is.EqualTo(bestandVorher[3]), "kein zweites Aufgabenereignis");
    }
}
