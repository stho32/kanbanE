using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// B0876 (R00089 K7; Angriffsmatrix I0198 N1–N7, M16, M17): eine an dieser Aufgabe entfernte Kennung bleibt für die Anlage vergeben; der Verlauf fremder Aufgaben
// wird nie gefragt, Recht und Sicht gelten vorher.
[TestFixture]
public sealed class TeilaufgabenAnlageSperreTests
{
    [Test]
    public async Task N1_Wenn_B_entfernt_ist_dann_ist_die_Anlage_mit_ihrer_Kennung_vergeben_ob_gleicher_oder_anderer_Text_und_nach_dem_Wiederherstellen_wieder_unveraendert()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();
        var erwartet = new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login));

        Assert.That(await welt.LegeAnAsync(welt.Mi, welt.Login, "B", b), Is.EqualTo(erwartet));
        Assert.That(await welt.LegeAnAsync(welt.Mi, welt.Login, "Anderer Text", b), Is.EqualTo(erwartet));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "nichts angelegt");
        Assert.That(welt.Meldungen(), Is.Empty);
        await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);
        Assert.That(await welt.LegeAnAsync(welt.Mi, welt.Login, "B", b), Is.EqualTo(new Teilaufgabenergebnis.Unveraendert(new Teilaufgabeneintrag(b, "B", false, 2))));
    }

    [Test]
    public async Task N2_N5_Wenn_die_Kennung_nur_an_einer_fremden_Aufgabe_entfernt_wurde_dann_wird_angelegt_und_eine_an_fremder_Aufgabe_vorhandene_bleibt_wie_heute_vergeben()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "E");
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.EntferneAsync(welt.Mi, welt.Zweite, [Teilaufgabenwelt.Wunsch(e)]);
        await welt.EntferneAsync(welt.Superadmin, welt.Gehalt, [Teilaufgabenwelt.Wunsch(g)]);
        var nieVergeben = Guid.NewGuid();

        var anE = await welt.LegeAnAsync(welt.Mi, welt.Login, "Aus T2", e);
        var anG = await welt.LegeAnAsync(welt.Mi, welt.Login, "Aus T3", g);
        var anNie = await welt.LegeAnAsync(welt.Mi, welt.Login, "Nie", nieVergeben);
        var vorhandenFremd = await welt.LegeAnAsync(welt.Mi, welt.Zweite, "B an T2", b);

        Assert.That(new[] { anE, anG, anNie }, Is.All.TypeOf<Teilaufgabenergebnis.Angelegt>(), "M16: kein Orakel über fremde Verläufe");
        Assert.That(vorhandenFremd, Is.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Zweite))), "wie heute");
    }

    [Test]
    public async Task N6_Wenn_Recht_oder_Sicht_fehlen_dann_kommt_403_oder_404_vor_der_Frage_nach_der_entfernten_Kennung()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        await welt.EntferneAsync(welt.Superadmin, welt.Gehalt, [Teilaufgabenwelt.Wunsch(g)]);

        Assert.That(await welt.LegeAnAsync(welt.Jb, welt.Login, "B", b), Is.EqualTo(new Teilaufgabenergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(welt.Login))), "M17");
        Assert.That(await welt.LegeAnAsync(welt.Mi, welt.Gehalt, "G", g), Is.EqualTo(new Teilaufgabenergebnis.AufgabeNichtGefunden()));
    }

    [Test]
    public async Task N7_Wenn_die_Anlage_und_das_Entfernen_derselben_Kennung_zusammentreffen_dann_gewinnt_eine_Reihenfolge_und_nie_ein_Fehler()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var anlage = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            anlage = Task.Run<Teilaufgabenergebnis?>(async () => await welt.LegeAnAsync(welt.Superadmin, welt.Login, "B", b));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
        });

        var entfernen = await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)], haken);

        Assert.That(entfernen, Is.TypeOf<Teilaufgabenergebnis.Entfernt>());
        Assert.That(await anlage, Is.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login))), "Entfernen zuerst: die Anlage ist vergeben");
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.Empty);
    }

    [Test]
    public async Task N3_N4_Wenn_die_Kennung_fehlt_oder_an_der_Aufgabe_steht_dann_bleibt_es_wie_heute()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");

        var ohneKennung = await welt.LegeAnAsync(welt.Mi, welt.Login, "Neu");
        var wiederholung = await welt.LegeAnAsync(welt.Mi, welt.Login, "B", b);
        var anderer = await welt.LegeAnAsync(welt.Mi, welt.Login, "Anders", b);

        Assert.That(ohneKennung, Is.TypeOf<Teilaufgabenergebnis.Angelegt>());
        Assert.That(wiederholung, Is.EqualTo(new Teilaufgabenergebnis.Unveraendert(new Teilaufgabeneintrag(b, "B", false, 1))));
        Assert.That(anderer, Is.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login))));
    }
}
