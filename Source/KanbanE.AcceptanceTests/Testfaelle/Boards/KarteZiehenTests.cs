using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KarteZiehenTests
{
    [Test]
    public async Task Wenn_zwei_Zuege_vor_der_ersten_Antwort_erfolgen_dann_bleibt_der_zweite_Stand()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenKarteInSpalteAsync("Zweite", "In Arbeit");
        await board.GegebenKarteInSpalteAsync("Erste", "In Arbeit");
        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();

        await seite.Boardsicht.ZieheZweimalVorDerErstenAntwortAsync(titel);

        Assert.That((await board.KartenAsync("Erledigt")).Select(karte => karte.Titel), Is.EqualTo(new[] { titel }));
        Assert.That(await board.KartenAsync("Zu erledigen"), Is.Empty);
        Assert.That((await board.BestandAsync())[4], Is.EqualTo(vorher[4] + 2));
    }

    [Test]
    public async Task Wenn_Touch_vor_Ablauf_der_Haltefrist_wischt_dann_scrollt_die_Spalte_ohne_Zug()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        for (var i = 0; i < 9; i++)
        {
            await board.GegebenKarteInSpalteAsync("Testkarte " + i, "Zu erledigen");
        }

        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(true, false));
        await seite.Boardsicht.WischeVorDerHaltefristAsync(titel);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That((await board.KartenAsync("Zu erledigen"))[0].Titel, Is.EqualTo(titel));
    }

    [Test]
    public async Task Wenn_Touch_am_rechten_Rand_haelt_dann_wird_die_letzte_Spalte_erreichbar()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(true, false));

        await seite.Boardsicht.ZieheAmRechtenRandBisErledigtAsync(titel);

        Assert.That((await board.KartenAsync("Erledigt")).Select(karte => karte.Titel), Is.EqualTo(new[] { titel }));
    }

    [Test]
    public async Task Wenn_die_Maus_am_unteren_Rand_haelt_dann_wird_Platz_50_erreichbar()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        for (var i = 0; i < 49; i++)
        {
            await board.GegebenKarteInSpalteAsync("Testkarte " + i, "Zu erledigen");
        }

        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.Boardsicht.ZieheAmUnterenRandBisAnsEndeAsync(titel);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That((await board.KartenAsync("Zu erledigen"))[49].Titel, Is.EqualTo(titel));
    }

    public static IEnumerable<TestCaseData> Zuege() =>
        from ausgang in Enum.GetValues<Bewegungsausgang>()
        from abbruch in Enum.GetValues<Ziehabbruch>()
        from eingabe in Enum.GetValues<Zieheingabe>()
        select new TestCaseData(ausgang, abbruch, eingabe);

    [TestCaseSource(nameof(Zuege))]
    public async Task Wenn_mi_zieht_dann_entscheidet_der_Ausgang_ueber_Bestaetigung_oder_Rueckkehr(
        Bewegungsausgang ausgang, Ziehabbruch abbruch, Zieheingabe eingabe)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "<b>x</b>";
        const string ziel = "In Arbeit";
        foreach (var andereKarte in new[] { "Server warten", "Bericht schreiben", "Anmeldung prüfen" })
        {
            await board.GegebenKarteInSpalteAsync(andereKarte, ziel);
        }

        var karte = await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var spalte = await board.SpalteAsync(AufgabeAnlegen.Board, ziel);
        if (ausgang == Bewegungsausgang.Bleibt)
        {
            await board.WennMiKarteAnPlatzLegtAsync(karte, titel, 2, false);
        }

        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(eingabe == Zieheingabe.Touch, false));
        await seite.Boardsicht.PruefeZugAsync(ausgang, abbruch, eingabe, titel, spalte);

        var hatGespeichert = ausgang == Bewegungsausgang.Bestaetigt && abbruch == Ziehabbruch.Keiner;
        if (hatGespeichert)
        {
            vorher[4] += 1;
        }

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        var sollInArbeitSein = hatGespeichert || ausgang == Bewegungsausgang.Bleibt;
        if (sollInArbeitSein)
        {
            Assert.That((await board.KartenAsync(ziel))[1].Titel, Is.EqualTo(titel));
        }
        else
        {
            Assert.That((await board.KartenAsync("Zu erledigen")).Select(karte => karte.Titel), Is.EqualTo(new[] { titel }));
        }
    }
}
