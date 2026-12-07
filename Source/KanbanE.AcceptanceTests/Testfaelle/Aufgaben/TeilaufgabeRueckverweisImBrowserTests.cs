using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00088 K11 im Browser (F0029, B0863, B0864): die Zeile „Ausgegliedert aus …“ im Aufgabenfenster der neuen Aufgabe (Artboard D0011 #teilaufgaben-ausgliedern-rueckverweis;
// Angriffsmatrix I0229 R7). Der Lesewert selbst ist über die API geprüft.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabeRueckverweisImBrowserTests
{
    [Test]
    public async Task K11_R7_Wenn_der_Titel_der_Quelle_wie_Markup_aussieht_dann_zeigt_das_Fenster_ihn_als_Text_mit_einem_Verweis_den_man_per_Tastatur_erreicht_und_der_zur_Quelle_fuehrt()
    {
        const string titel = """<img src=x onerror="window.__x=1"> [x](javascript:window.__x=1) 😀""";
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var stand = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).GetProperty("version").GetInt32();
        Assert.That((await fall.WennFelderGesendetWerdenAsync(mi, fall.Rechnung, new { titel, version = stand })).Status, Is.EqualTo(200));
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var neu = Guid.Parse(AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen")
            .GetProperty("id").GetString()!);
        await using var seite = await fall.WennMiDasFensterOeffnetAsync(neu);
        var fenster = seite.Aufgabenfenster;
        fenster.BeobachteSkriptdialoge();

        await fenster.ZeigtRueckverweisAsync("entwicklung#2", titel);
        await fenster.RueckverweisIstReinerTextAsync();
        await fenster.RueckverweisZeigtAufAsync("entwicklung", fall.Rechnung);
        Assert.That(fenster.Skriptdialoge, Is.Zero);
        await fenster.FolgeDemRueckverweisPerTastaturAsync();

        await fenster.WartetAufAdresseMitEndeAsync($"/aufgabe/{fall.Rechnung}");
        await fenster.GenauEinSichtbarerDialogHeisstAsync($"entwicklung#2 {titel}");
        await fenster.ZeigtKeinenRueckverweisAsync();
    }

    [TestCase(false, 1120)]
    [TestCase(true, 1120)]
    [TestCase(false, 320)]
    [TestCase(true, 320)]
    public async Task K11_Wenn_der_Rueckverweis_lang_ist_dann_bleibt_er_hell_dunkel_und_bei_320_px_ohne_waagerechtes_Scrollen_lesbar(bool dunkel, int breite)
    {
        var titel = string.Concat(Enumerable.Repeat("Sehr langer Titel ohne Ende ", 6)).TrimEnd();
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var stand = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).GetProperty("version").GetInt32();
        Assert.That((await fall.WennFelderGesendetWerdenAsync(mi, fall.Rechnung, new { titel, version = stand })).Status, Is.EqualTo(200));
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var neu = Guid.Parse(AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen")
            .GetProperty("id").GetString()!);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(neu), "board", new Darstellung(false, dunkel));
        await seite.Aufgabenfenster.SetzeBreiteAsync(breite);

        await seite.Aufgabenfenster.ZeigtRueckverweisAsync("entwicklung#2", titel);

        Assert.That(await seite.Aufgabenfenster.RueckverweisIstImVierEckAsync(), Is.True, "kein waagerechtes Scrollen, die Zeile bricht um");
    }

    [Test]
    public async Task K11_Wenn_die_Aufgabe_nicht_ausgegliedert_ist_dann_gibt_es_keine_Zeile_und_keinen_Platzhalter()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.WennMiDasFensterOeffnetAsync(fall.Rechnung);

        await seite.Aufgabenfenster.ZeigtKeinenRueckverweisAsync();
    }

    [Test]
    public async Task R1_Wenn_die_Quelle_fuer_den_Leser_unsichtbar_ist_dann_fehlt_die_Zeile_im_Fenster_ganz()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var neu = Guid.Parse(AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen")
            .GetProperty("id").GetString()!);
        await fall.GegebenDieAufgabeIstVomBoardGenommenAsync(fall.Rechnung, "entwicklung");
        await using var seite = await fall.WennMiDasFensterOeffnetAsync(neu);

        await seite.Aufgabenfenster.ZeigtKeinenRueckverweisAsync();
    }

    private static string Kennung(Apiantwort antwort) =>
        AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("text").GetString()!, false, 1));
}
