using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00130 F0096 (I0080): die Seite „Einrichten · Berichte“ im Browser — Stand, Speichern und Zurücksetzen, Meldungen am Feld, Recht, Nachladen ohne Neuladen, Fremdtext, Darstellung.
// Die Wortlaute sind die des freigegebenen Artboards D0008.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class BerichtsbasisImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_beide_Werte_setzt_und_zuruecksetzt_dann_zeigt_die_Seite_nach_jeder_Antwort_den_Stand_und_Meldungen_stehen_am_Feld()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");

        await mi.OeffneBerichteUeberEinrichtenAsync();
        await mi.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");
        await mi.SiehtDieSpaltenauswahlAsync("Abschlussspalte folgen (derzeit: Erledigt)", "Zu erledigen", "Prüfung", "In Arbeit", "Erledigt");
        await mi.SpeichernIstOhneAenderungGesperrtAsync();
        await mi.ZuruecksetzenIstOhneWertGesperrtAsync();

        await mi.GibtDasBerichtsdatumEinAsync("01.11.2026");
        await mi.WaehltDieErledigtspalteAsync("Prüfung");
        await mi.SpeichertDasBerichtsdatumAsync();
        await welt.DannLiestDieApiAsync("2026-11-01", null);
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");
        await mi.SpeichertDieErledigtspalteAsync();
        await welt.DannLiestDieApiAsync("2026-11-01", "Prüfung");
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");
        await mi.SpeichernIstOhneAenderungGesperrtAsync();

        foreach (var falsch in new[] { "31.12.1999", "01.01.2101" })
        {
            await mi.GibtDasBerichtsdatumEinAsync(falsch);
            await mi.SpeichertDasBerichtsdatumAsync();
            await mi.SiehtDenDatumsfehlerAsync("Gib ein Datum vom 01.01.2000 bis zum 31.12.2100 ein.");
        }

        foreach (var falsch in new[] { "30.02.2026", "2026-11-01", "1.11.2026", "٠١.١١.٢٠٢٦", "morgen" })
        {
            await mi.GibtDasBerichtsdatumEinAsync(falsch);
            await mi.SpeichertDasBerichtsdatumAsync();
            await mi.SiehtDenDatumsfehlerAsync("Gib ein gültiges Datum im Format TT.MM.JJJJ ein.");
        }

        await welt.DannLiestDieApiAsync("2026-11-01", "Prüfung");
        await mi.GibtDasBerichtsdatumEinAsync("01.01.2100");
        await mi.SiehtDenZukunftshinweisAsync("Vor dem 01.01.2100 zeigen die Berichte keine Tage.");
        await mi.SetztDasBerichtsdatumZurueckAsync();
        await welt.DannLiestDieApiAsync(null, "Prüfung");
        await mi.SiehtDenBerichtsstandAsync("", "Prüfung");
        await mi.SetztDieErledigtspalteZurueckAsync();
        await welt.DannLiestDieApiAsync(null, null);
        await mi.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");
        await mi.ZuruecksetzenIstOhneWertGesperrtAsync();
    }

    [Test]
    public async Task Wenn_Tk_Jb_oder_der_Superadmin_die_Berichte_aufrufen_dann_gilt_das_Recht_und_beim_Verlust_des_Rechts_steht_Kein_Recht()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        foreach (var wer in new[] { "tk", "jb" })
        {
            await using var seite = await welt.ImBrowserAufEntwicklungAsync(wer);
            await seite.OeffneBerichtePerAdresseAsync("entwicklung");
            await seite.SiehtKeinRechtBeiDenBerichtenAsync();
        }

        await using var superadmin = await welt.ImBrowserAufEntwicklungAsync("superadmin");
        await superadmin.OeffneBerichtePerAdresseAsync("entwicklung");
        await superadmin.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");
    }

    [Test]
    public async Task Wenn_ein_anderer_Mensch_einen_Wert_setzt_oder_eine_Spalte_umbenennt_dann_laedt_die_offene_Seite_nach_und_laesst_die_Eingabe_stehen()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");
        await welt.WarteAufOffeneStroemeAsync(1);

        await welt.AndereSitzungSetztAsync("2026-11-01", "Prüfung");
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");

        await mi.GibtDasBerichtsdatumEinAsync("02.1");
        await welt.AndereSitzungBenenntDieSpalteUmAsync("Prüfung", "Review");
        await mi.SiehtDenBerichtsstandAsync("02.1", "Review");
        await welt.AndereSitzungSetztAsync(null, null);
        await mi.SiehtDenBerichtsstandAsync("02.1", "Abschlussspalte folgen (derzeit: Erledigt)");
    }

    [Test]
    public async Task Wenn_eine_Spalte_ein_Markenwort_mit_Tag_heisst_dann_steht_sie_als_Text_und_bei_360_Pixel_bleibt_alles_ohne_waagrechtes_Scrollen()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await welt.GegebenEineSpalteMitDemNamenAsync("<b>x</b>");
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", dunkel: true, breite: 360);

        await mi.OeffneBerichtePerAdresseAsync("entwicklung");

        await mi.SiehtDieSpaltenauswahlAsync("Abschlussspalte folgen (derzeit: <b>x</b>)", "Zu erledigen", "Prüfung", "In Arbeit", "Erledigt", "<b>x</b>");
        await mi.DieBerichteHabenKeinWaagrechtesScrollenAsync();
    }

    [Test]
    public async Task Wenn_die_Antwort_aussteht_dann_bleibt_die_Anzeige_und_ein_zweites_Speichern_sendet_nichts_und_der_Zukunftshinweis_folgt_dem_heutigen_Tag()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");

        var morgen = DateTime.Now.AddDays(1);
        var heute = DateTime.Now;
        await mi.GibtDasBerichtsdatumEinAsync(morgen.ToString("dd.MM.yyyy"));
        await mi.SiehtDenZukunftshinweisAsync($"Vor dem {morgen:dd.MM.yyyy} zeigen die Berichte keine Tage.");
        await mi.GibtDasBerichtsdatumEinAsync(heute.ToString("dd.MM.yyyy"));
        await mi.SiehtDenZukunftshinweisAsync("");

        var steuerung = await mi.HaeltDieSpeicherungDesDatumsAnAsync();
        steuerung.Eingabe = "01.11.2026";
        await mi.GibtDasBerichtsdatumEinAsync(steuerung.Eingabe);
        await mi.SpeichertDasBerichtsdatumAsync();
        await mi.DieSeiteSendetNochNichtsMehrAlsEinmalAsync(steuerung);
        await welt.DannLiestDieApiAsync(null, null);
        steuerung.Gib();

        await welt.DannLiestDieApiAsync("2026-11-01", null);
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Abschlussspalte folgen (derzeit: Erledigt)");
        await mi.SpeichernIstOhneAenderungGesperrtAsync();
    }

    [Test]
    public async Task Wenn_das_Board_fuenfzig_Spalten_hat_dann_bietet_die_Seite_alle_in_Reihenfolge_an_und_jede_Wahl_setzt_genau_ihre_Spalte()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await welt.GegebenEinBoardMitFuenfzigSpaltenAsync();
        var namen = await welt.SpaltennamenInReihenfolgeAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");

        await mi.OeffneBerichtePerAdresseAsync("entwicklung");

        Assert.That(namen, Has.Count.EqualTo(50));
        await mi.SiehtDieSpaltenauswahlAsync(["Abschlussspalte folgen (derzeit: Erledigt)", .. namen]);
        await mi.WaehltDieErledigtspalteAsync("Spalte 23");
        await mi.SpeichertDieErledigtspalteAsync();
        await welt.DannLiestDieApiAsync(null, "Spalte 23");
    }

    [Test]
    public async Task Wenn_die_gewaehlte_Spalte_entfernt_wurde_dann_sagt_die_Seite_dass_es_sie_nicht_mehr_gibt_und_bietet_sie_nicht_mehr_an()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");
        await welt.WarteAufOffeneStroemeAsync(1);
        await mi.WaehltDieErledigtspalteAsync("Prüfung");

        await welt.AndereSitzungEntferntDieSpalteAsync("Prüfung");

        await mi.SiehtDenSpaltenfehlerAsync("Die Spalte gibt es nicht mehr.");
        await mi.SiehtDieSpaltenauswahlAsync("Abschlussspalte folgen (derzeit: Erledigt)", "Zu erledigen", "In Arbeit", "Erledigt");
        await welt.DannLiestDieApiAsync(null, null);
    }

    // Nach jeder bestätigten Antwort zeigt der Reiter den Serverstand: das gesendete Feld folgt ihm, auch wenn der Mensch dort etwas anderes stehen hatte; das andere Feld behält seinen Entwurf.
    [Test]
    public async Task Wenn_Mi_mit_Entwurf_im_Feld_zuruecksetzt_oder_speichert_dann_zeigt_das_gesendete_Feld_den_Serverstand_und_das_andere_behaelt_seinen_Entwurf()
    {
        const string folgen = "Abschlussspalte folgen (derzeit: Erledigt)";
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await welt.AndereSitzungSetztAsync("2026-11-01", "Prüfung");
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");

        await mi.WaehltDieErledigtspalteAsync("In Arbeit");
        await mi.GibtDasBerichtsdatumEinAsync("02.11.2026");
        await mi.SetztDieErledigtspalteZurueckAsync();
        await welt.DannLiestDieApiAsync("2026-11-01", null);
        await mi.SiehtDenBerichtsstandAsync("02.11.2026", folgen);

        await mi.WaehltDieErledigtspalteAsync("In Arbeit");
        await mi.GibtDasBerichtsdatumEinAsync("05.11.2026");
        await mi.SetztDasBerichtsdatumZurueckAsync();
        await welt.DannLiestDieApiAsync(null, null);
        await mi.SiehtDenBerichtsstandAsync("", "In Arbeit");

        await mi.GibtDasBerichtsdatumEinAsync("03.11.2026");
        await mi.SpeichertDasBerichtsdatumAsync();
        await welt.DannLiestDieApiAsync("2026-11-03", null);
        await mi.SiehtDenBerichtsstandAsync("03.11.2026", "In Arbeit");

        await mi.GibtDasBerichtsdatumEinAsync("04.11");
        await mi.SpeichertDieErledigtspalteAsync();
        await welt.DannLiestDieApiAsync("2026-11-03", "In Arbeit");
        await mi.SiehtDenBerichtsstandAsync("04.11", "In Arbeit");
    }

    // Solange der Server nichts bestätigt hat, bleiben Eingabe und Warnung stehen; der Reiter gibt nie einen unbestätigten Wert als gespeichert aus.
    [Test]
    public async Task Wenn_die_Antwort_des_Speicherns_verloren_geht_und_das_Nachladen_scheitert_dann_bleiben_Eingabe_und_Warnung_bis_der_Server_den_Stand_bestaetigt()
    {
        const string folgen = "Abschlussspalte folgen (derzeit: Erledigt)";
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("", folgen);
        var netz = await mi.LegtDasNetzNachBedarfLahmAsync();

        netz.SpeicherungOhneAntwort = true;
        netz.LesenFaelltAus = true;
        await mi.GibtDasBerichtsdatumEinAsync("01.11.2026");
        await mi.WaehltDieErledigtspalteAsync("Prüfung");
        await mi.SpeichertDasBerichtsdatumAsync();
        await mi.SiehtDieWarnungKeineBestaetigungAsync(true);
        await welt.DannLiestDieApiAsync("2026-11-01", null);
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");

        await mi.LaedtDenNeuenStandAsync(netz);
        await mi.SiehtDieWarnungKeineBestaetigungAsync(true);
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");
        await mi.LaedtDenNeuenStandAsync(netz);
        await mi.SiehtDieWarnungKeineBestaetigungAsync(true);
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");

        netz.LesenFaelltAus = false;
        await mi.LaedtDenNeuenStandAsync(netz);
        await mi.SiehtDieWarnungKeineBestaetigungAsync(false);
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", folgen);
    }

    [Test]
    public async Task Wenn_die_Antwort_des_Zuruecksetzens_verloren_geht_dann_bleibt_das_Datum_stehen_und_die_Warnung_sichtbar()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await welt.AndereSitzungSetztAsync("2026-11-01", "Prüfung");
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");
        var netz = await mi.LegtDasNetzNachBedarfLahmAsync();
        netz.SpeicherungOhneAntwort = true;
        netz.LesenFaelltAus = true;

        await mi.SetztDasBerichtsdatumZurueckAsync();

        await mi.SiehtDieWarnungKeineBestaetigungAsync(true);
        await welt.DannLiestDieApiAsync(null, "Prüfung");
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");

        await mi.SetztDieErledigtspalteZurueckAsync();
        await mi.SiehtDieWarnungKeineBestaetigungAsync(true);
        await welt.DannLiestDieApiAsync(null, null);
        await mi.SiehtDenBerichtsstandAsync("01.11.2026", "Prüfung");
    }

    // R00130 Kriterium 187: Tastaturlauf und Kontrast 4,5:1 bei 360 px, hell und dunkel.
    [Test]
    public async Task Wenn_Mi_die_Berichte_nur_mit_der_Tastatur_bedient_dann_fuehrt_Tab_durch_alle_Elemente_mit_sichtbarem_Fokus_und_Eingabe_speichert()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");

        await mi.DieBerichteHabenKeinWaagrechtesScrollenAsync();
        await mi.DieTastaturFuehrtInReihenfolgeDurchDieBedienelementeMitSichtbaremFokusAsync();
        await mi.GibtDasBerichtsdatumEinAsync("01.11.2026");
        await mi.SpeichertDasBerichtsdatumPerEingabetasteAsync();
        await welt.DannLiestDieApiAsync("2026-11-01", null);
    }

    [Test]
    public async Task Wenn_Mi_die_Berichte_bei_360_Pixel_ansieht_dann_haelt_jeder_Text_samt_Fehler_und_Hinweis_4_5_zu_1_in_hell_und_beiden_dunkeln()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        await mi.OeffneBerichtePerAdresseAsync("entwicklung");
        await mi.SiehtDenBerichtsstandAsync("", "Abschlussspalte folgen (derzeit: Erledigt)");
        await mi.GibtDasBerichtsdatumEinAsync("morgen");
        await mi.SpeichertDasBerichtsdatumAsync();
        await mi.SiehtDenDatumsfehlerAsync("Gib ein gültiges Datum im Format TT.MM.JJJJ ein.");

        await mi.JederTextDerBerichteHaelt45ZuEinInAllenThemenBei360PixelAsync();
    }
}
