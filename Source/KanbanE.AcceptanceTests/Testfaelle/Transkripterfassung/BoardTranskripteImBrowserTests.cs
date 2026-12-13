using KanbanE.AcceptanceTests.Testsprache.Transkripterfassung;

namespace KanbanE.AcceptanceTests.Testfaelle.Transkripterfassung;

// B1353–B1355 (R00135 F0100, I0082): der Reiter „Transkripte“ unter „Einrichten“ im Browser — Wahl senden (nur Geändertes, ein Aufruf), Meldungen, Recht, Nachladen ohne Neuladen,
// Fensterfokus, unbestätigte Antwort, Tastatur und Kontrast bei 360 px. Die Wortlaute sind die des Artboards D0008 #transkripte.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class BoardTranskripteImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_waehlt_dann_sendet_die_Seite_je_Wahl_einen_Aufruf_und_zeigt_erst_nach_der_Antwort_den_Serverstand()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieTranskriptwahlAsync();
        await mi.OeffneTranskripteUeberEinrichtenAsync();

        await mi.SiehtDieDreiOptionenAsync();
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");
        await mi.WaehltTranskriptAsync("vorgabe");
        Assert.That(steuerung.Aufrufe, Is.Empty, "die schon gewählte Option sendet nichts");

        await mi.WaehltTranskriptAsync("aus");
        await mi.SiehtDieTranskriptwahlAsync("aus", "eigen", "Vorgabe (derzeit an)");
        Assert.That(await welt.LiesAsync("jb"), Is.EqualTo("aus/board/an"));
        Assert.That(steuerung.Aufrufe.Single(), Is.EqualTo("PUT {\"erfassen\":false}"), "an und aus gehen als PUT mit genau einem Feld");
        await mi.DieGewaehlteOptionIstNichtNurDurchFarbeErkennbarAsync("aus");

        await mi.WaehltTranskriptAsync("an");
        await mi.SiehtDieTranskriptwahlAsync("an", "eigen", "Vorgabe (derzeit an)");
        Assert.That(await welt.LiesAsync("jb"), Is.EqualTo("an/board/an"), "ein Wert gleich der Vorgabe ist ein eigener Wert");
        Assert.That(steuerung.Aufrufe.Last(), Is.EqualTo("PUT {\"erfassen\":true}"));

        await mi.WaehltTranskriptAsync("vorgabe");
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");
        Assert.That(await welt.LiesAsync("jb"), Is.EqualTo("an/vorgabe/an"));
        Assert.That(steuerung.Aufrufe.Last(), Is.EqualTo("DELETE"), "„Vorgabe“ geht als DELETE ohne Körper");
        Assert.That(steuerung.Aufrufe, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task Wenn_die_Seite_sendet_dann_bleibt_der_bestaetigte_Stand_stehen_die_Gruppe_ist_gesperrt_und_ein_zweiter_Versuch_sendet_nichts()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieTranskriptwahlAsync();
        await mi.OeffneTranskripteUeberEinrichtenAsync();
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");

        steuerung.Anhalten = true;
        await mi.WaehltTranskriptAsync("aus");
        await mi.SiehtDenTranskripthinweisAsync("„aus“ wird gespeichert …");
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");
        await mi.VersuchtTrotzSperreTranskriptZuWaehlenAsync("an");
        await mi.WaehltTranskriptMitDerTastaturAsync("ArrowRight");
        Assert.That(steuerung.Aufrufe, Has.Count.EqualTo(1), "während des Sendens geht nichts weiter hinaus");
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");

        steuerung.Gib();
        await mi.SiehtDieTranskriptwahlAsync("aus", "eigen", "Vorgabe (derzeit an)");
        await mi.SiehtDenTranskripthinweisAsync("");
    }

    [Test]
    public async Task Wenn_die_Antwort_ausbleibt_dann_warnt_die_Seite_sperrt_die_Gruppe_und_Neuen_Stand_laden_gibt_sie_frei()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        var steuerung = await mi.BeobachtetDieTranskriptwahlAsync();
        await mi.OeffneTranskripteUeberEinrichtenAsync();
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");

        steuerung.AntwortVerloren = true;
        await mi.WaehltTranskriptAsync("aus");
        await mi.SiehtDieWarnungKeineBestaetigungBeiDenTranskriptenAsync(true);
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");
        await mi.VersuchtTrotzSperreTranskriptZuWaehlenAsync("an");
        Assert.That(steuerung.Aufrufe, Has.Count.EqualTo(1), "nach der unbestätigten Antwort sendet die Seite nicht erneut");
        Assert.That(await welt.LiesAsync("jb"), Is.EqualTo("aus/board/an"), "der Server hat gespeichert, die Seite weiß es nicht");

        steuerung.AntwortVerloren = false;
        await mi.LaedtDenNeuenTranskriptstandAsync();
        await mi.SiehtDieWarnungKeineBestaetigungBeiDenTranskriptenAsync(false);
        await mi.SiehtDieTranskriptwahlAsync("aus", "eigen", "Vorgabe (derzeit an)");
    }

    [Test]
    public async Task Wenn_Tk_Jb_oder_der_Superadmin_den_Reiter_aufrufen_dann_gilt_das_Recht_und_ein_unbekanntes_Board_zeigt_nichts()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        foreach (var wer in new[] { "tk", "jb" })
        {
            await using var seite = await welt.ImBrowserAufEntwicklungAsync(wer);
            await seite.OeffneTranskriptePerAdresseAsync("entwicklung");
            await seite.SiehtKeinRechtBeiDenTranskriptenAsync();
            await seite.OeffneTranskriptePerAdresseAsync("gibt-es-nicht");
            await seite.SiehtDasBoardNichtBeiDenTranskriptenAsync();
        }

        await using var superadmin = await welt.ImBrowserAufEntwicklungAsync("superadmin");
        await superadmin.OeffneTranskriptePerAdresseAsync("entwicklung");
        await superadmin.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");
    }

    [Test]
    public async Task Wenn_ein_anderer_Mensch_waehlt_oder_die_Vorgabe_wechselt_dann_laedt_die_Seite_nach_und_meldet_es_erst_danach()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneTranskripteUeberEinrichtenAsync();
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");
        await welt.WarteAufOffeneStroemeAsync(1);

        await welt.WaehleAsync("ra", false);
        await mi.SiehtDieTranskriptwahlAsync("aus", "eigen", "Vorgabe (derzeit an)");
        await mi.SiehtDenTranskripthinweisAsync("Einstellung aktualisiert.");

        await welt.StelleVorgabeAsync(false);
        await mi.KehrtZumFensterZurueckAsync();
        await mi.SiehtDenTranskripthinweisAsync("Die Vorgabe wurde geändert: derzeit aus.");
        await mi.SiehtDieTranskriptwahlAsync("aus", "eigen", "Vorgabe (derzeit aus)");

        await welt.SetzeZurueckAsync("ra");
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit aus)");
    }

    [Test]
    public async Task Wenn_Mi_den_Reiter_nur_mit_der_Tastatur_bedient_dann_waehlen_die_Pfeiltasten_und_der_Fokus_ist_sichtbar()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        var steuerung = await mi.BeobachtetDieTranskriptwahlAsync();
        await mi.OeffneTranskriptePerAdresseAsync("entwicklung");
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");

        await mi.DieTranskripteHabenKeinWaagrechtesScrollenAsync();
        await mi.DieTastaturFuehrtDurchDieTranskriptwahlMitSichtbaremFokusAsync();
        await mi.WaehltTranskriptMitDerTastaturAsync("ArrowLeft");
        await mi.SiehtDieTranskriptwahlAsync("aus", "eigen", "Vorgabe (derzeit an)");
        Assert.That(steuerung.Aufrufe.Single(), Is.EqualTo("PUT {\"erfassen\":false}"), "die Pfeiltaste wählt wie ein Klick und sendet einmal");
    }

    [Test]
    public async Task Wenn_Mi_den_Reiter_bei_360_Pixel_ansieht_dann_haelt_jeder_Text_4_5_zu_1_in_hell_und_beiden_dunkeln()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        await mi.OeffneTranskriptePerAdresseAsync("entwicklung");
        await mi.SiehtDieTranskriptwahlAsync("vorgabe", "folgt", "Vorgabe (derzeit an)");

        await mi.JederTextDerTranskripteHaelt45ZuEinInAllenThemenBei360PixelAsync();
    }
}
