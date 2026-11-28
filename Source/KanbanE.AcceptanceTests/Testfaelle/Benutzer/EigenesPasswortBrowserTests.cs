using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using static KanbanE.AcceptanceTests.Testsprache.Benutzer.EigenesPasswort;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture, Category("Akzeptanz")]
public class EigenesPasswortBrowserTests
{
    [Test]
    public async Task Wenn_mi_im_browser_aendert_dann_bleibt_mi_angemeldet_und_nur_das_neue_gilt()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();
        await seite.TippePasswoerterAsync(Alt, Neu, Neu);

        await seite.SendePasswortaenderungAsync();
        await seite.PruefePassworterfolgAsync();
        await seite.NeuLadenAsync();
        await seite.WarteAufPasswortzustandAsync("passwort-eingabe");
        await seite.PruefePassworteingabenAsync("", "", "");
        await seite.MeldeAbAsync();
        await seite.MeldeAnAsync("mi", Alt);
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden-fehlgeschlagen"));
        await seite.MeldeAnAsync("mi", Neu);
        await seite.WarteAufPasswortzustandAsync("passwort-eingabe");
        await seite.PruefePassworteingabenAsync("", "", "");
    }

    [Test]
    public async Task Wenn_mi_sich_vertippt_dann_bleiben_alle_eingaben_bis_zur_korrektur()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();
        await seite.TippePasswoerterAsync(Vertippt, Neu, Neu);

        await seite.SendePasswortaenderungAsync();
        await seite.PruefePasswortfehlerAsync("bisheriges", "Das bisherige Passwort stimmt nicht");
        await seite.PruefePassworteingabenAsync(Vertippt, Neu, Neu);
        await new EigenesPasswort(instanz).NurDiesesPasswortGiltAsync(Alt, Neu);
        await seite.KorrigiereBisherigesAsync(Alt);
        await seite.SendePasswortaenderungAsync();
        await seite.PruefePassworterfolgAsync();
    }

    [TestCase(Neu, Vertippt, "wiederholung", "Wiederholung stimmt nicht")]
    [TestCase("kurz-pw-011", "kurz-pw-011", "neues", "mindestens 12 Zeichen")]
    [TestCaseSource(nameof(LangesPasswort))]
    public async Task Wenn_mi_ungueltig_eingibt_dann_bleiben_die_eingaben_und_nichts_wird_gesendet(string neues, string wiederholung, string feld, string meldung)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();
        await seite.BeobachtePasswortaenderungAsync(Task.CompletedTask);
        await seite.TippePasswoerterAsync(Alt, neues, wiederholung);

        await seite.SendePasswortaenderungAsync();

        await seite.PruefePasswortfehlerAsync(feld, meldung);
        await seite.PruefePassworteingabenAsync(Alt, neues, wiederholung);
        Assert.That(seite.Aenderungsanfragen, Is.Zero);
        await new EigenesPasswort(instanz).NurDiesesPasswortGiltAsync(Alt, Neu);
        await seite.TippePasswoerterAsync(Alt, Neu, Neu);
        await seite.SendePasswortaenderungAsync();
        await seite.PruefePassworterfolgAsync();
        Assert.That(seite.Aenderungsanfragen, Is.EqualTo(1), "Positivkontrolle des Anfragezählers");
    }

    [TestCase("503"), TestCase("Abbruch")]
    public async Task Wenn_die_aenderung_nicht_klappt_dann_bleiben_eingaben_und_altes_passwort(string ausfall)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.BeobachtePasswortaenderungAsync(freigabe.Task, ausfall);
        await seite.TippePasswoerterAsync(Alt, Neu, Neu);

        try
        {
            await seite.SendePasswortaenderungAsync();
            await seite.PruefeAenderungSendetAsync();
        }
        finally
        {
            freigabe.TrySetResult();
        }

        await seite.PruefePasswortausfallAsync();
        await seite.PruefePassworteingabenAsync(Alt, Neu, Neu);
        Assert.That(seite.Aenderungsanfragen, Is.EqualTo(1));
        await new EigenesPasswort(instanz).NurDiesesPasswortGiltAsync(Alt, Neu);
    }

    private static IEnumerable<TestCaseData> LangesPasswort()
    {
        var lang = new string('a', 129);
        yield return new TestCaseData(lang, lang, "neues", "höchstens 128 Zeichen");
    }
}
