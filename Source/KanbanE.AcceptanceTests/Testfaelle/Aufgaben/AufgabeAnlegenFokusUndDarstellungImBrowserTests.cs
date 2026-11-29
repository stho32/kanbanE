using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit 3 zu I0094 nach dem UX-Review: Fokus nach dem Anlegen (WCAG 2.4.3), lange Titel in der Bestätigung (WCAG 1.4.10),
// Tastenkürzel nach schnellem Wiederöffnen.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AufgabeAnlegenFokusUndDarstellungImBrowserTests
{
    private static readonly string[] Spalten = ["Zu erledigen", "In Arbeit", "Erledigt"];

    // Alle drei Spalten × sofortige oder verzögerte Leseantwort × Anlegen (Fenster zu) oder Anlegen und nächste (Fenster offen, dann Escape).
    public static IEnumerable<TestCaseData> SpalteMalLesetempoMalAusgang()
    {
        for (var spalte = 0; spalte < Spalten.Length; spalte++)
        {
            foreach (var verzoegert in new[] { false, true })
            {
                foreach (var offenLassen in new[] { false, true })
                {
                    var name = $"{Spalten[spalte]}, {(verzoegert ? "verzögert" : "sofort")}, {(offenLassen ? "offen lassen" : "anlegen")}";
                    yield return new TestCaseData(spalte, verzoegert, offenLassen).SetArgDisplayNames(name);
                }
            }
        }
    }

    [TestCaseSource(nameof(SpalteMalLesetempoMalAusgang))]
    public async Task Wenn_mi_ueber_das_Spalten_Plus_anlegt_dann_bleibt_der_Spaltenknopf_nach_dem_Nachlesen_fokussiert(
        int spaltenindex, bool verzoegert, bool offenLassen)
    {
        var spalte = Spalten[spaltenindex];
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var sicht = seite.Boardsicht;
        Spaltenlesungen? lesungen = null;
        if (verzoegert)
        {
            lesungen = await sicht.HalteSpaltenlesungenAnAsync("entwicklung");
        }

        await dialog.OeffneUeberPlusAsync(spalte);
        await dialog.TippeTitelAsync("Login reparieren");
        if (offenLassen)
        {
            await dialog.LegeAnUndLasseOffenAsync();
            await dialog.WarteAufAnsageAsync("angelegt");
        }
        else
        {
            await dialog.LegeAnAsync();
            await dialog.IstZuAsync();
        }

        if (lesungen is not null)
        {
            await lesungen.WarteAufAsync(1);
            await lesungen.GibFreiAsync(0);
        }

        // Erst wenn die Spalte neu gezeichnet ist (die Karte steht da), zählt der Fokus: vorher stünde er noch auf dem alten Knopf.
        await sicht.ZeigtAufgabenAsync(spaltenindex, ("#1", "Login reparieren", "mi"));
        if (offenLassen)
        {
            await dialog.SchliesseMitEscapeAsync();
        }

        await dialog.PlusIstFokussiertAsync(spalte);
        Assert.That(await dialog.FokussierterKnopfAsync(), Is.EqualTo($"Neue Aufgabe in {spalte}"), "nicht BODY");
        lesungen?.GibAllesFrei();
        await sicht.HebeAbfangenAufAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_ein_gueltiger_Titel_aus_200_W_bei_320_px_bestaetigt_wird_dann_scrollt_nichts_waagerecht_und_der_Titel_ist_lesbar(bool dunkel)
    {
        var titel = new string('W', 200);
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync(new Darstellung(false, dunkel));
        var dialog = seite.Aufgabendialog;
        await dialog.SetzeFenstergroesseAsync(320, 500);
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync(titel);

        await dialog.LegeAnUndLasseOffenAsync();

        await dialog.BestaetigungNenntDenTitelAsync(titel);
        var breiten = await dialog.MissBreitenAsync();
        Assert.That(breiten[0], Is.LessThanOrEqualTo(breiten[1]), "Fenster: Scrollbreite gegen Innenbreite");
        Assert.That(breiten[2], Is.LessThanOrEqualTo(breiten[3]), "Bestätigungszeile: Scrollbreite gegen Innenbreite");
        Assert.That(breiten[4], Is.LessThanOrEqualTo(breiten[5]), "Seite: Scrollbreite gegen Innenbreite");
        Assert.That(breiten[1], Is.GreaterThan(0));
    }

    [Test]
    public async Task Wenn_mi_ueber_das_Spalten_Plus_oeffnet_schliesst_und_sofort_wieder_oeffnet_dann_sendet_Strg_Enter_genau_einmal_und_zeigt_den_Titelfehler()
    {
        const int Durchlaeufe = 10;
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();

        for (var durchlauf = 1; durchlauf <= Durchlaeufe; durchlauf++)
        {
            await dialog.FokussierePlusAsync("In Arbeit");
            await dialog.DrueckeAsync("Enter");
            await dialog.DrueckeAsync("Escape");
            await dialog.DrueckeAsync("Enter");
            await dialog.IstOffenMitFokusImTitelAsync();

            await dialog.LegeAnAsync();

            await dialog.ZeigtTitelfehlerAsync("");
            Assert.That(dialog.Anlegeanfragen, Is.EqualTo(durchlauf), $"Durchlauf {durchlauf}: genau eine Anfrage je Strg+Enter");
            await dialog.SchliesseMitEscapeAsync();
        }
    }
}
