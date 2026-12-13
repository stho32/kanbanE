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
}
