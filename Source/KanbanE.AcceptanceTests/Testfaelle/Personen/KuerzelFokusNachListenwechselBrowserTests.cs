using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// Nacharbeit I0199/I0200 (UX-Befund WCAG 2.4.3/2.4.7): nach dem Kürzelwechsel hält der Fokus ein sichtbares Ziel — auch solange die Liste lädt —
// und steht danach auf der geänderten Zeilenaktion oder, wenn die Suche sie ausblendet, im Suchfeld. Nur Tastatur, verzögerte Listenantwort.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelFokusNachListenwechselBrowserTests
{
    public enum Maske
    {
        Personen,
        Benutzer
    }

    public enum Suche
    {
        Ohne,
        NachDemAltenKuerzel
    }

    private const int Verzoegerung = 1500;

    private static IEnumerable<TestCaseData> MaskenMalSuche() =>
        from maske in Enum.GetValues<Maske>()
        from suche in Enum.GetValues<Suche>()
        select new TestCaseData(maske, suche).SetName($"{maske}_{suche}");

    [TestCaseSource(nameof(MaskenMalSuche))]
    public async Task Wenn_das_Kuerzel_per_Tastatur_zu_z9_wechselt_dann_haelt_der_Fokus_nie_BODY_und_endet_auf_der_Zeilenaktion_oder_im_Suchfeld(Maske maske, Suche suche)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await using var browser = await welt.ImBrowserAsync(true);
        var alt = maske == Maske.Personen ? "pk" : "sa";
        var (suchfeld, zeilen, laedt, erfolg) = await OeffneAsync(browser, maske);
        if (suche == Suche.NachDemAltenKuerzel)
        {
            await suchfeld.FillAsync(alt);
            await Expect(zeilen).ToHaveCountAsync(1);
        }

        var dialog = browser.Kuerzel;
        var alteAktion = AktionVon(browser, maske, alt);
        await alteAktion.FocusAsync();
        await dialog.VerzoegereListenAsync(Verzoegerung);
        await browser.Personen.DrueckeAsync("Enter");
        await Expect(dialog.Dialog).ToBeVisibleAsync();
        await dialog.WechsleMitTastaturAsync("z9");
        await Expect(erfolg).ToContainTextAsync("heißt jetzt z9.");
        var beobachtet = await dialog.BeobachteFokusAsync(Verzoegerung + 1000);

        Assert.That(beobachtet, Has.None.EqualTo("BODY"), "der Fokus liegt nie auf BODY, auch nicht während die Liste lädt");
        var erwartet = suche == Suche.Ohne ? AktionVon(browser, maske, "z9") : suchfeld;
        await Expect(erwartet).ToBeFocusedAsync();
        Assert.That(await dialog.IstFokusSichtbarAsync(), Is.True, "der Fokus ist sichtbar");
        if (suche == Suche.NachDemAltenKuerzel)
        {
            await Expect(laedt).ToBeHiddenAsync();
        }
    }

    private static async Task<(ILocator Suchfeld, ILocator Zeilen, ILocator Laedt, ILocator Erfolg)> OeffneAsync(Anmeldeseite browser, Maske maske)
    {
        if (maske == Maske.Personen)
        {
            await browser.Personen.OeffneUeberKontomenueAsync();
            return (browser.Personen.Suchfeld, browser.Personen.Zeilen, browser.Personen.Laedt, browser.Personen.Status);
        }

        await browser.Benutzer.OeffneUeberKontoUndNavigationAsync();
        return (browser.Benutzer.Suchfeld, browser.Benutzer.Zeilen, browser.Benutzer.Laedt, browser.Benutzer.Erfolg);
    }

    private static ILocator AktionVon(Anmeldeseite browser, Maske maske, string kuerzel) =>
        maske == Maske.Personen ? browser.Kuerzel.ZeilenaktionDerPerson(kuerzel) : browser.Benutzer.ZeileVon(kuerzel).Locator("button[data-aktion=kuerzel]");
}
