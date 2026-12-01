using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungsregisterBrowserTests
{
    [TestCase(false, 1024)]
    [TestCase(true, 1024)]
    [TestCase(false, 320)]
    public async Task Wenn_im_Browser_gepflegt_wird_dann_bleibt_Fremdtext_Text_und_Entfernen_ist_bestaetigt(bool dunkel, int breite)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await using var browser = await register.MeldeImBrowserAnAsync(dunkel, breite);
        var anwendungen = browser.Anwendungen;
        await anwendungen.OeffneUeberKontoAsync();
        await anwendungen.PruefeLeeresRegisterAsync();
        foreach (var eintrag in new[] { KanbanD, new("xs", "Probe", "javascript:alert(1)"), new("ht", "HTML", "<b>x</b>") })
        {
            await anwendungen.LegeAnAsync(eintrag);
            await anwendungen.PruefeReinenTextAsync(eintrag);
        }

        await anwendungen.LegeAnAsync(KanbanD with { Name = "Nicht speichern" });
        await anwendungen.PruefeKuerzelkonfliktUndBrichAbAsync(KanbanD.Kuerzel, "Nicht speichern");
        var geaendert = KanbanD with { Name = "kanbanD Server", Repository = null };
        await anwendungen.AendereBeiFestemKuerzelAsync(geaendert);
        await anwendungen.PruefeReinenTextAsync(geaendert);
        await anwendungen.EntferneNachAbbruchUndBestaetigungAsync(geaendert);
        await browser.NeuLadenAsync();
        await anwendungen.PruefeReinenTextAsync(new("xs", "Probe", "javascript:alert(1)"));
        await anwendungen.PruefeFehltAsync(geaendert);
    }

    [Test]
    public async Task Wenn_der_Browser_Repositorytext_anzeigt_dann_verbindet_sich_nur_die_Positivkontrolle()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.PruefeRepositorytextOhneVerbindungAsync(auchImBrowser: true);
    }

    [Test]
    public async Task Wenn_die_Pflege_verzoegert_abgewiesen_wird_dann_bleibt_die_Liste_lesbar_und_weitere_Pflege_ist_gesperrt()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1024);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.PruefeVerzoegertenRechtsverlustAsync(Gitreview, KanbanD);
        await register.ErwarteRegisterAsync(KanbanD);
    }

    [TestCase(false, 1280)]
    [TestCase(true, 360)]
    public async Task Wenn_am_Ende_der_vollen_Liste_per_Tastatur_gespeichert_wird_dann_ist_die_Zeile_mit_Fokusring_sichtbar(bool dunkel, int breite)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        var zeilen = Enumerable.Range(1, 50).Select(nummer => new Anwendungszeile($"k{nummer:D2}", $"Anwendung {nummer:D2}", null)).ToArray();
        foreach (var zeile in zeilen)
        {
            await register.TrageEinAsync(zeile);
        }

        await using var browser = await register.MeldeImBrowserAnAsync(dunkel, breite);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        await browser.Anwendungen.AendereLetzteZeilePerTastaturUndPruefeSichtbarenFokusAsync(zeilen[^1] with { Name = "Zuletzt geändert" });
    }

    [Test]
    public async Task Wenn_die_Instanzeinstellungen_bei_640_Pixeln_stehen_dann_passt_der_gemeinsame_Kopf_in_den_Sichtbereich()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await using var browser = await register.MeldeImBrowserAnAsync(false, 640);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        foreach (var bereich in new[] { "anwendungen", "signale", "klassen" })
        {
            await browser.Anwendungen.WechsleZuBereichUndPruefeKopfAsync(bereich);
        }
    }
}
