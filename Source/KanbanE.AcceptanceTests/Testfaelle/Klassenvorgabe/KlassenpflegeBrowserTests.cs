using KanbanE.AcceptanceTests.Testsprache.Klassenvorgabe;
using KanbanE.AcceptanceTests.Treiber;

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

    // R00061 US-4, K6 (Matrix-Kandidat M10): ein Altwert bleibt lesbar und wird beim Ändern am Feld korrigiert, nichts still umgeschrieben.
    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_eine_Bezeichnung_aus_der_Vorversion_einen_Richtungsumschalter_traegt_dann_bleibt_sie_lesbar_und_das_Aendern_zeigt_den_Fehler_am_Feld(bool dunkel, int breite)
    {
        const string altwert = "Alt\u202Ewert";
        await using var pflege = await Klassenpflege.GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(new Klassenzeile("alt", "Altwert", "amber"))).Status, Is.EqualTo(201));
        await pflege.GegebenDieBezeichnungAusDerVorversionAsync("alt", altwert);
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { new Klassenzeile("alt", altwert, "amber") }), "Lesen: Zeichen für Zeichen unverändert");
        Klassenpflege.ErwarteAbweisung(await pflege.AendereAsync(new Klassenzeile("alt", altwert, "blue")), 400, "klasse.bezeichnung-ungueltig");
        await using var browser = await pflege.MeldeImBrowserAnAsync(dunkel, breite);
        var klassen = browser.Klassen;
        await klassen.OeffneUeberKontoAsync();
        await klassen.PruefeTextAsync(altwert);

        await klassen.AendereNurDieFarbeAsync(altwert, "Blau");

        await klassen.PruefeBezeichnungsfehlerAmFeldAsync(altwert);
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { new Klassenzeile("alt", altwert, "amber") }), "die Farbe bleibt amber");
        await klassen.SpeichereDieBezeichnungAsync("Altwert");
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { new Klassenzeile("alt", "Altwert", "blue") }));
    }

    // Muss 2 des UX-Reviews #193: die Feldmeldung wird als Alert angesagt (WCAG 4.1.3); Fokus und Entwurf bleiben im Feld.
    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_eine_neue_Klasse_mit_Richtungsumschalter_per_Enter_gesendet_wird_dann_steht_genau_ein_Alert_am_Feld_und_der_Entwurf_bleibt(bool dunkel, int breite)
    {
        const string entwurf = "a\u202Eb";
        await using var pflege = await Klassenpflege.GegebenEingerichteteInstanzAsync();
        await using var browser = await pflege.MeldeImBrowserAnAsync(dunkel, breite);
        await browser.Klassen.OeffneUeberKontoAsync();

        await browser.Klassen.LegeMitEnterAnAsync("neu", entwurf);

        await browser.Klassen.PruefeBezeichnungsfehlerAmFeldAsync(entwurf);
        Assert.That(await pflege.LiesAsync(), Is.Empty);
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
