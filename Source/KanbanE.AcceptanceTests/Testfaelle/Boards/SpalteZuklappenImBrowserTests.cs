using static KanbanE.AcceptanceTests.Testsprache.Boards.Spaltenlage;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class SpalteZuklappenImBrowserTests
{
    [Test]
    public async Task Wenn_Tom_eine_Karte_in_Miras_Streifen_bewegt_dann_steigt_die_Zahl_still()
    {
        await using var fall = await GegebenEntwicklungAsync();
        await fall.GegebenSiebenFertigeKartenAsync();
        var karte = await fall.GegebenKarteAsync(Arbeit, "Zug von Tom");
        await using var mira = await fall.WennEntwicklungOeffnetAsync("mi");
        var sicht = mira.Spaltenlage;
        await mira.Beschreibung.WarteBisDerStromOffenIstAsync();
        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.IstStreifenAsync(Fertig, 7);
        await sicht.IstStillAsync();
        await sicht.BeobachteAnsagenAsync();

        await fall.WennTomNachErledigtBewegtAsync(karte);

        await sicht.IstStreifenAsync(Fertig, 8);
        await sicht.SchalterIstFokussiertAsync(Fertig);
        await sicht.HatKeineAnsageErzeugtAsync();
    }

    [Test]
    public async Task Wenn_Tom_auf_dem_Streifen_loslaesst_dann_sendet_nur_das_offene_Vergleichsziel_einen_Zug()
    {
        await using var fall = await GegebenEntwicklungAsync();
        await fall.GegebenSiebenFertigeKartenAsync();
        await fall.GegebenKarteAsync(Arbeit, "Weitere Arbeit");
        await fall.GegebenKarteAsync(Arbeit, "Noch mehr Arbeit");
        await fall.GegebenKarteAsync(Arbeit, "Nicht auf Streifen ablegen");
        await using var tom = await fall.WennEntwicklungOeffnetAsync("tk");
        var sicht = tom.Spaltenlage;
        await sicht.KlickeSchalterAsync(Fertig);
        await sicht.IstStreifenAsync(Fertig, 7);
        Assert.That(await tom.Boardsicht.KartenanzahlAsync(1), Is.EqualTo(3));

        await sicht.ZieheErstAufDenStreifenDannInsOffeneZielAsync("Nicht auf Streifen ablegen", Fertig, Offen);

        await sicht.IstStreifenAsync(Fertig, 7);
        Assert.That(await tom.Boardsicht.KartenanzahlAsync(1), Is.EqualTo(2));
        Assert.That(tom.Konsolenfehler, Is.Empty);
    }
}
