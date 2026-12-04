using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using Verwaltung = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
public sealed class FeldansageBrowserTests
{
    [Test]
    public async Task Wenn_die_Oberflaeche_ausgeliefert_wird_dann_ist_jede_Feldmeldung_ein_Alert()
    {
        await using var welt = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(false);
        await browser.PruefeAlleFeldmeldungenSindAlertsAsync();
    }

    [TestCase("   ", "", "Der Titel braucht 1 bis 200 Zeichen.")]
    [TestCase("Login reparieren", "zz", "Mindestens ein Kürzel ist unbekannt.")]
    public async Task Wenn_eine_neue_Aufgabe_abgewiesen_wird_dann_steht_im_fokussierten_Feld_genau_ein_Alert(string titel, string zustaendige, string meldung)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var browser = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await browser.Aufgabendialog.OeffneMitNAsync();
        await browser.FuelleAufgabenangabenAsync(titel, zustaendige);

        await browser.Aufgabendialog.LegeAnAsync();

        await browser.PruefeAufgabenfeldansageAsync(titel, meldung);
    }

    [TestCase(true, "Die Wiederholung stimmt nicht mit dem neuen Passwort überein.")]
    [TestCase(false, "Das bisherige Passwort stimmt nicht. Bitte prüfe es.")]
    public async Task Wenn_ein_Passwort_abgewiesen_wird_dann_steht_im_fokussierten_Feld_genau_ein_Alert(bool wiederholungWeichtAb, string meldung)
    {
        await using var welt = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(false);
        await browser.OeffnePasswortaenderungAsync();
        var wiederholung = EigenesPasswort.Neu;
        if (wiederholungWeichtAb)
        {
            wiederholung += "-abweichend";
        }
        await browser.TippePasswoerterAsync(EigenesPasswort.Vertippt, EigenesPasswort.Neu, wiederholung);

        await browser.SendePasswortaenderungAsync();

        await browser.PruefePasswortfeldansageAsync(meldung, fokusAmFeld: true);
    }
}
