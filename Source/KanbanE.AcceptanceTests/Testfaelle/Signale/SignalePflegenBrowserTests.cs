using KanbanE.AcceptanceTests.Testsprache.Signale;

namespace KanbanE.AcceptanceTests.Testfaelle.Signale;

[TestFixture, Category("Akzeptanz")]
public sealed class SignalePflegenBrowserTests
{
    [TestCase(false, 1024)]
    [TestCase(true, 1024)]
    [TestCase(false, 320)]
    public async Task Signal_pflegen_zeigt_Faellig_Fehler_und_Bezeichnungen_als_Text(bool dunkel, int breite)
    {
        await using var pflege = await Signalpflege.GegebenEingerichteteInstanzAsync();
        await using var browser = await pflege.MeldeImBrowserAnAsync(true, dunkel, breite);
        var signale = browser.Signale;
        await signale.OeffneUeberKontoAsync();
        await signale.PruefeReihenfolgeAsync("Fällig");

        await signale.LegeAnAsync("fragen", "Ich habe Fragen", "Violett");
        await signale.PruefeReihenfolgeAsync("Ich habe Fragen", "Fällig");
        await signale.LegeAnAsync("doppelt", "ich habe fragen", "Rot");
        await signale.PruefeDoppelteBezeichnungUndBrichAbAsync("ich habe fragen");
        await signale.AendereAsync("Ich habe Fragen", "fragen", "Fragen offen", "Blau");
        await browser.NeuLadenAsync();
        await signale.PruefeReihenfolgeAsync("Fragen offen", "Fällig");
        await signale.LegeAnAsync("text", "<b>x</b>", "Blau");
        await signale.PruefeTextAsync("<b>x</b>");
        await signale.EntferneMitBestaetigungAsync("Fragen offen");
        await signale.PruefeReihenfolgeAsync("<b>x</b>", "Fällig");
    }

    [Test]
    public async Task Mi_hat_keinen_MenuEintrag_und_der_Direktaufruf_fuehrt_zur_Startseite()
    {
        await using var pflege = await Signalpflege.GegebenEingerichteteInstanzAsync();
        await using var browser = await pflege.MeldeImBrowserAnAsync(false, false, 1024);
        await browser.Signale.PruefeKeinenZugangAsync();
    }

    [Test]
    public async Task Verzoegerte_Ladestoerung_zeigt_den_Fokus_auf_Wiederholen_und_laesst_sich_beheben()
    {
        await using var pflege = await Signalpflege.GegebenEingerichteteInstanzAsync();
        await using var browser = await pflege.MeldeImBrowserAnAsync(true, false, 1024);
        await browser.Signale.PruefeVerzoegertenLadefehlerUndWiederholungAsync();
    }

    [Test]
    public async Task Beim_Senden_sind_Eingaben_gesperrt_und_403_laesst_die_Liste_lesbar()
    {
        await using var pflege = await Signalpflege.GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Signalpflege.Fragen)).Status, Is.EqualTo(201));
        await using var browser = await pflege.MeldeImBrowserAnAsync(true, false, 1024);
        await browser.Signale.OeffneUeberKontoAsync();
        await browser.Signale.PruefeSendendeAbweisungAsync();
    }
}
