using KanbanE.AcceptanceTests.Testsprache.Klassenvorgabe;

namespace KanbanE.AcceptanceTests.Testfaelle.Klassenvorgabe;

[TestFixture, Category("Akzeptanz")]
public sealed class KlassenpflegeBrowserTests
{
    [TestCase(false, 1024)]
    [TestCase(true, 1024)]
    [TestCase(false, 320)]
    public async Task Palette_und_eigene_Farbe_sind_sichtbar_und_Entfernen_wird_bestaetigt(bool dunkel, int breite)
    {
        await using var pflege = await Klassenpflege.GegebenEingerichteteInstanzAsync();
        await using var browser = await pflege.MeldeImBrowserAnAsync(dunkel, breite);
        var klassen = browser.Klassen;
        await klassen.OeffneUeberKontoAsync();
        await klassen.PruefeReihenfolgeUndVorschauAsync();

        await klassen.LegeAnAsync("bug", "Fehler", "Rot");
        await klassen.PruefeReihenfolgeUndVorschauAsync("Fehler");
        await klassen.LegeAnAsync("feature", "Funktion", "#b04a8c");
        await klassen.PruefeReihenfolgeUndVorschauAsync("Fehler", "Funktion");
        await klassen.PruefeEigeneVorschauAsync("Funktion", "#b04a8c");
        await klassen.LegeAnAsync("kaputt", "Bleibt stehen", "#12345");
        await klassen.PruefeFormfehlerUndBrichAbAsync("#12345");

        await klassen.LegeAnAsync("text", "<b>x</b>", "Blau");
        await klassen.PruefeTextAsync("<b>x</b>");
        await klassen.EntferneMitBestaetigungAsync("Fehler");
        await browser.NeuLadenAsync();
        await klassen.PruefeReihenfolgeUndVorschauAsync("Funktion", "<b>x</b>");
    }

    [Test]
    public async Task Ein_ungueltiger_Farbwert_aus_einer_Antwort_wird_nicht_als_Stil_eingesetzt()
    {
        await using var pflege = await Klassenpflege.GegebenEingerichteteInstanzAsync();
        await using var browser = await pflege.MeldeImBrowserAnAsync(false, 1024);

        await browser.Klassen.PruefeDieFarbgrenzeBeiEinerAntwortAsync();
    }

    [Test]
    public async Task Bei_verzoegerter_Abweisung_bleibt_die_Liste_lesbar_und_die_Pflege_ist_gesperrt()
    {
        await using var pflege = await Klassenpflege.GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Klassenpflege.Bug)).Status, Is.EqualTo(201));
        await using var browser = await pflege.MeldeImBrowserAnAsync(false, 1024);
        await browser.Klassen.OeffneUeberKontoAsync();

        await browser.Klassen.PruefeVerzoegertenRechtsverlustAsync();
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Klassenpflege.Bug }));
    }
}
