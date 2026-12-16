using KanbanE.AcceptanceTests.Testsprache.Boards;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 F0121 (I0076), Nacharbeit zum UX-Review: ein unfertiger Entwurf wird nie von selbst gespeichert. Escape und das Neuzeichnen der Liste (fremde Änderung, Weckruf) lösen keine Anfrage aus;
// Entwurf, Fokus und Textauswahl bleiben erhalten. Eine unvollständige Zahl („3e“, „-“) ist eine Feldmeldung, kein Leeren. Das Ende der Probe ist immer eine eigene, gewollte Anfrage
// (Positivkontrolle und Reihenfolge): was vorher fälschlich gesendet worden wäre, stünde vor ihr in der Liste der Anfragen.
public sealed partial class SpalteneinstellungenImBrowserTests
{
    private const string WipText = "Gib eine ganze Zahl von 1 bis 9999 ein oder lass das Feld leer.";

    // Abnahme-Probe A (UX-Review Muss 1): „In Arbeit“ mit Notiz „nur Fertiges“ und WIP-Grenze 3; Entwurf „Verwerfen“ bzw. 8, Escape: keine Anfrage, die bisherigen Werte bleiben.
    [Test]
    public async Task Wenn_Escape_einen_Entwurf_verwirft_dann_gibt_es_keine_Anfrage_und_die_bisherigen_Werte_bleiben()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"wipGrenze":3,"notiz":"nur Fertiges"}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.NotizFeld("In Arbeit").FillAsync("Verwerfen");
        await mi.NotizFeld("In Arbeit").PressAsync("Escape");
        await Expect(mi.NotizFeld("In Arbeit")).ToHaveValueAsync("nur Fertiges");
        await Expect(mi.NotizFeld("In Arbeit")).ToBeFocusedAsync();
        await mi.WipFeld("In Arbeit").FillAsync("8");
        await mi.WipFeld("In Arbeit").PressAsync("Escape");
        await Expect(mi.WipFeld("In Arbeit")).ToHaveValueAsync("3");
        await Expect(mi.WipFeld("In Arbeit")).ToBeFocusedAsync();
        await mi.TasteAsync("Tab");

        await SendeDieBarriereUndPruefeAsync(welt, mi, inArbeit, "3|nur Fertiges|-|human|0");
    }

    // Abnahme-Probe B (UX-Review Muss 1): zwei Fenster; im zweiten steht ein unbestätigter Notizentwurf, das erste ändert die Farbe einer anderen Spalte. Gespeichert wird nur die Farbe;
    // der Entwurf bleibt ein lokaler Entwurf, der Fokus bleibt im Feld, die Textauswahl (hier die Zeichen 3 bis 8) bleibt, wie sie war.
    [Test]
    public async Task Wenn_eine_fremde_Aenderung_die_Liste_neu_zeichnet_dann_speichert_das_Fenster_den_Entwurf_nicht_und_behaelt_Fokus_und_Textauswahl()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        var erledigt = await welt.Einrichten.IdAsync("Erledigt");
        await using var erstes = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await using var zweites = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await erstes.OeffneSpaltenUeberEinrichtenAsync();
        await zweites.OeffneSpaltenUeberEinrichtenAsync();
        await zweites.NotizFeld("Erledigt").PressSequentiallyAsync("Noch nicht fertig");
        await zweites.WaehleImFeldAuswahlAsync(zweites.NotizFeld("Erledigt"), 3, 8);
        var lesungen = zweites.Boardlesungen("entwicklung");

        await erstes.WaehleFarbeAsync("In Arbeit", "Grün");

        await Expect(zweites.Farboption("In Arbeit", "Grün")).ToBeCheckedAsync();
        await WarteBisEsNachgelesenHatAsync(zweites, lesungen + 1);
        await Expect(zweites.NotizFeld("Erledigt")).ToHaveValueAsync("Noch nicht fertig");
        await Expect(zweites.NotizFeld("Erledigt")).ToBeFocusedAsync();

        var auswahl = await zweites.AuswahlImFeldAsync(zweites.NotizFeld("Erledigt"));

        // Das Ende: ein weiteres Zeichen und die Eingabetaste senden den Entwurf gewollt. Genau diese eine Anfrage steht in der Liste; eine Speicherung durch das Neuzeichnen stünde davor
        // (mit dem Text ohne das Zeichen, die gewollte Anfrage folgte als zweite).
        await zweites.NotizFeld("Erledigt").PressAsync("End");
        await zweites.NotizFeld("Erledigt").PressSequentiallyAsync("!");
        await zweites.NotizFeld("Erledigt").PressAsync("Enter");
        await WarteAufAsync(welt, erledigt, "-|Noch nicht fertig!|-|-|0");
        Assert.That(zweites.Einstellungsanfragen, Is.EqualTo(1), "nur die gewollte Anfrage der Eingabetaste, keine vom Neuzeichnen");
        Assert.That(await welt.Einrichten.Api.LiesEinstellungenAsync("entwicklung", welt.Einrichten.Mi, inArbeit), Is.EqualTo("-|-|green|-|0"), "die Farbe des ersten Fensters steht, sonst nichts");
        Assert.That(auswahl, Is.EqualTo((3, 8)), "die Textauswahl des Entwurfs blieb beim Neuzeichnen stehen");
    }

    // Abnahme-Probe zu Muss 2 (UX-Review): „3e“ und „-“ sind für den Browser ein leerer Feldwert mit `validity.badInput`; das ist kein bewusstes Leeren. Enter und Tab melden am Feld,
    // senden nichts, die Grenze bleibt.
    [TestCase("3e", "Enter")]
    [TestCase("3e", "Tab")]
    [TestCase("-", "Enter")]
    [TestCase("-", "Tab")]
    public async Task Wenn_die_WIP_Grenze_unvollstaendig_eingegeben_wird_dann_meldet_das_Feld_den_Fehler_und_die_Grenze_bleibt(string eingabe, string taste)
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"wipGrenze":3}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.WipFeld("In Arbeit").ClickAsync();
        await mi.TasteAsync("Control+A");
        await mi.WipFeld("In Arbeit").PressSequentiallyAsync(eingabe);
        await mi.TasteAsync(taste);

        await mi.SiehtDieMeldungAmFeldAsync("In Arbeit", 0, WipText);
        await Expect(mi.WipFeld("In Arbeit")).ToHaveAttributeAsync("aria-invalid", "true");
        await SendeDieBarriereUndPruefeAsync(welt, mi, inArbeit, "3|-|-|human|0");
    }

    // Gegenprobe zu Muss 2: ein tatsächlich geleertes Feld ist Absicht und setzt die Grenze zurück.
    [Test]
    public async Task Wenn_die_WIP_Grenze_bewusst_geleert_wird_dann_wird_sie_zurueckgesetzt()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"wipGrenze":3}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.WipFeld("In Arbeit").ClickAsync();
        await mi.TasteAsync("Control+A");
        await mi.TasteAsync("Backspace");
        await mi.TasteAsync("Enter");

        await WarteAufAsync(welt, inArbeit, "-|-|-|-|0");
        Assert.That(mi.Einstellungsanfragen, Is.EqualTo(1));
    }

    // Klasse „unfertige Eingabe“ zusammen mit dem Neuzeichnen: nach der Meldung zeichnet eine fremde Änderung die Zeile neu; das neue, leer wirkende Feld gilt weiter als unvollständig,
    // die Eingabetaste sendet nichts und die Meldung steht noch.
    [Test]
    public async Task Wenn_nach_einer_unvollstaendigen_Zahl_die_Liste_neu_gezeichnet_wird_dann_bleibt_die_Meldung_und_Enter_sendet_nichts()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"wipGrenze":3}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        await mi.WipFeld("In Arbeit").ClickAsync();
        await mi.TasteAsync("Control+A");
        await mi.WipFeld("In Arbeit").PressSequentiallyAsync("3e");
        await mi.TasteAsync("Enter");
        await mi.SiehtDieMeldungAmFeldAsync("In Arbeit", 0, WipText);

        var lesungen = mi.Boardlesungen("entwicklung");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"farbe":"teal"}""");
        await Expect(mi.Farboption("In Arbeit", "Petrol")).ToBeCheckedAsync();
        await WarteBisEsNachgelesenHatAsync(mi, lesungen + 1);
        await Expect(mi.WipFeld("In Arbeit")).ToBeFocusedAsync();
        await mi.TasteAsync("Enter");

        await mi.SiehtDieMeldungAmFeldAsync("In Arbeit", 0, WipText);
        await SendeDieBarriereUndPruefeAsync(welt, mi, inArbeit, "3|-|teal|human|0");
    }

    // Abnahme-Probe zu Nacharbeit 3 (Entwicklertest Muss): nach einer fremden Farbänderung wird die Zeile neu gezeichnet; das neue Feld trägt den Entwurf, der Browser kennt dafür kein „change“.
    // Das Verlassen eines gültigen, geänderten Notiz- oder WIP-Felds mit Tab und mit Klick sendet genau eine Anfrage; Stand per GET und ein frisch geöffnetes Fenster bestätigen den Wert.
    [TestCase("notiz", "Tab")]
    [TestCase("notiz", "Klick")]
    [TestCase("wip", "Tab")]
    [TestCase("wip", "Klick")]
    public async Task Wenn_nach_einer_fremden_Aenderung_ein_gueltiger_Entwurf_mit_Tab_oder_Klick_verlassen_wird_dann_geht_genau_eine_Anfrage_raus(string feld, string weg)
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var erledigt = await welt.Einrichten.IdAsync("Erledigt");
        await using var erstes = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await using var zweites = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await erstes.OeffneSpaltenUeberEinrichtenAsync();
        await zweites.OeffneSpaltenUeberEinrichtenAsync();
        var eingabe = feld == "notiz" ? zweites.NotizFeld("Erledigt") : zweites.WipFeld("Erledigt");
        await eingabe.PressSequentiallyAsync(feld == "notiz" ? "Spätere Notiz" : "5");
        var lesungen = zweites.Boardlesungen("entwicklung");

        await erstes.WaehleFarbeAsync("In Arbeit", "Grün");
        await Expect(zweites.Farboption("In Arbeit", "Grün")).ToBeCheckedAsync();
        await WarteBisEsNachgelesenHatAsync(zweites, lesungen + 1);
        await Expect(eingabe).ToBeFocusedAsync();
        Assert.That(zweites.Einstellungsanfragen, Is.Zero, "das Neuzeichnen sendet nichts");

        if (weg == "Tab")
        {
            await zweites.TasteAsync("Tab");
        }
        else
        {
            await zweites.KlickeNebenDieFelderAsync();
        }

        var erwartet = feld == "notiz" ? "-|Spätere Notiz|-|-|0" : "5|-|-|-|0";
        await WarteAufAsync(welt, erledigt, erwartet);
        await SendeDieBarriereMitVorangehenderAnfrageAsync(welt, zweites);
        await using var frisch = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await frisch.OeffneSpaltenUeberEinrichtenAsync();
        await Expect(feld == "notiz" ? frisch.NotizFeld("Erledigt") : frisch.WipFeld("Erledigt")).ToHaveValueAsync(feld == "notiz" ? "Spätere Notiz" : "5");
    }

    // Gegenproben zur selben Lage (fremde Änderung zeichnet neu): Escape verwirft ohne Anfrage; eine unvollständige Zahl meldet am Feld ohne Anfrage, auch beim Verlassen mit Tab;
    // ein Feld ohne Änderung sendet beim Verlassen nichts.
    [TestCase("Escape")]
    [TestCase("unvollständig")]
    [TestCase("unberührt")]
    public async Task Wenn_nach_einer_fremden_Aenderung_kein_gueltiger_Entwurf_vorliegt_dann_sendet_das_Verlassen_des_Felds_nichts(string fall)
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await using var erstes = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await using var zweites = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await erstes.OeffneSpaltenUeberEinrichtenAsync();
        await zweites.OeffneSpaltenUeberEinrichtenAsync();
        var feld = fall == "unvollständig" ? zweites.WipFeld("Erledigt") : zweites.NotizFeld("Erledigt");
        if (fall == "unberührt")
        {
            await feld.FocusAsync();
        }
        else
        {
            await feld.PressSequentiallyAsync(fall == "unvollständig" ? "3e" : "Wird verworfen");
        }

        var lesungen = zweites.Boardlesungen("entwicklung");
        await erstes.WaehleFarbeAsync("In Arbeit", "Grün");
        await Expect(zweites.Farboption("In Arbeit", "Grün")).ToBeCheckedAsync();
        await WarteBisEsNachgelesenHatAsync(zweites, lesungen + 1);
        await Expect(feld).ToBeFocusedAsync();

        if (fall == "Escape")
        {
            await zweites.TasteAsync("Escape");
            await Expect(feld).ToHaveValueAsync("");
        }

        await zweites.TasteAsync("Tab");

        if (fall == "unvollständig")
        {
            await zweites.SiehtDieMeldungAmFeldAsync("Erledigt", 0, WipText);
        }

        await SendeDieBarriereUndPruefeAsync(welt, zweites, inArbeit, "-|-|green|human|0");
    }

    private static async Task SendeDieBarriereMitVorangehenderAnfrageAsync(Spalteneinstellen welt, KanbanE.AcceptanceTests.Treiber.Anmeldeseite seite)
    {
        Assert.That(seite.Einstellungsanfragen, Is.EqualTo(1), "genau die Anfrage des Verlassens");
        await seite.EigentuemerFeld("Erledigt").SelectOptionAsync("human");
        for (var versuch = 0; versuch < 50 && seite.Einstellungsanfragen < 2; versuch++)
        {
            await Task.Delay(100);
        }

        Assert.That(seite.Einstellungsanfragen, Is.EqualTo(2), "die Schlussanfrage ist die zweite, davor und dazwischen nichts");
    }

    // Die gewollte Schlussanfrage („Eigentümer: Mensch“) kommt nach allem, was zu prüfen war: steht sie als einzige Anfrage der Seite in der Liste und ist der Stand wie erwartet,
    // hat vorher nichts gesendet.
    private static async Task SendeDieBarriereUndPruefeAsync(Spalteneinstellen welt, KanbanE.AcceptanceTests.Treiber.Anmeldeseite seite, int spalte, string erwarteterStand)
    {
        await seite.EigentuemerFeld("In Arbeit").SelectOptionAsync("human");
        await WarteAufAsync(welt, spalte, erwarteterStand);
        Assert.That(seite.Einstellungsanfragen, Is.EqualTo(1), "nur die gewollte Schlussanfrage, nichts davor");
    }
}
