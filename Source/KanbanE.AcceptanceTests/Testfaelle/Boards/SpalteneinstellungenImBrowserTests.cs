using KanbanE.AcceptanceTests.Testsprache.Boards;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 F0121 (I0076): die Einstellungen je Spalte auf „Einrichten · Spalten“ im Browser — Stand zeigen, nur Geändertes senden, Meldung am Feld mit erhaltener Eingabe,
// Nachladen im zweiten Fenster, Fremdtext als Text, 360 px. Die Wortlaute sind die des Artboards D0008 #spalten-einstellungen.
[TestFixture]
[Category("Akzeptanz")]
public sealed partial class SpalteneinstellungenImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_Einstellungen_setzt_dann_zeigt_die_Seite_den_Stand_sendet_nur_Geaendertes_und_meldet_Fehler_am_Feld_mit_erhaltener_Eingabe()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi,
            """{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await Expect(mi.WipFeld("In Arbeit")).ToHaveValueAsync("3");
        await Expect(mi.NotizFeld("In Arbeit")).ToHaveValueAsync("nur Fertiges");
        await Expect(mi.EigentuemerFeld("In Arbeit")).ToHaveValueAsync("human");
        await Expect(mi.TrennerSchalter("In Arbeit")).ToBeCheckedAsync();
        await Expect(mi.WipFeld("Erledigt")).ToHaveValueAsync("");
        await Expect(mi.TrennerSchalter("Erledigt")).Not.ToBeCheckedAsync();

        await mi.WaehleFarbeAsync("In Arbeit", "Rot");
        await WarteAufAsync(welt, inArbeit, "3|nur Fertiges|red|human|1");
        await mi.WipFeld("In Arbeit").FillAsync("10000");
        await mi.WipFeld("In Arbeit").PressAsync("Enter");
        await Expect(mi.Feldmeldungen("In Arbeit").First).ToHaveTextAsync("Gib eine ganze Zahl von 1 bis 9999 ein oder lass das Feld leer.");
        await Expect(mi.WipFeld("In Arbeit")).ToHaveValueAsync("10000");
        await Expect(mi.WipFeld("In Arbeit")).ToHaveAttributeAsync("aria-invalid", "true");
        Assert.That(await welt.Einrichten.Api.LiesEinstellungenAsync("entwicklung", welt.Einrichten.Mi, inArbeit), Is.EqualTo("3|nur Fertiges|red|human|1"), "der Fehler vor dem Senden schrieb nichts");

        await mi.WipFeld("In Arbeit").FillAsync("");
        await mi.WipFeld("In Arbeit").PressAsync("Enter");
        await mi.NotizFeld("In Arbeit").FillAsync("   ");
        await mi.NotizFeld("In Arbeit").PressAsync("Enter");
        await Expect(mi.Feldmeldungen("In Arbeit").Nth(1)).ToHaveTextAsync("Gib mehr als Leerzeichen ein oder leere das Feld.");
        await WarteAufAsync(welt, inArbeit, "-|nur Fertiges|red|human|1");
        await mi.EigentuemerFeld("In Arbeit").SelectOptionAsync("");
        await mi.TrennerSchalter("In Arbeit").UncheckAsync();
        await WarteAufAsync(welt, inArbeit, "-|nur Fertiges|red|-|0");
    }

    [Test]
    public async Task Wenn_Mi_in_einem_Fenster_die_Farbe_setzt_dann_zeigt_das_zweite_Fenster_sie_ohne_Neuladen_und_behaelt_den_Entwurf()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        await using var erstes = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await using var zweites = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await erstes.OeffneSpaltenUeberEinrichtenAsync();
        await zweites.OeffneSpaltenUeberEinrichtenAsync();
        await zweites.NotizFeld("Erledigt").PressSequentiallyAsync("Entwurf bleibt");

        await erstes.WaehleFarbeAsync("In Arbeit", "Grün");

        await Expect(zweites.Farboption("In Arbeit", "Grün")).ToBeCheckedAsync();
        await Expect(zweites.NotizFeld("Erledigt")).ToHaveValueAsync("Entwurf bleibt");
        await Expect(zweites.NotizFeld("Erledigt")).ToBeFocusedAsync();
    }

    [Test]
    public async Task Wenn_eine_Notiz_Markup_enthaelt_dann_steht_sie_als_Text_und_bei_360_px_scrollt_die_Seite_nicht_waagrecht()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"notiz":"<img src=x onerror=window.__x=1>"}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await Expect(mi.NotizFeld("In Arbeit")).ToHaveValueAsync("<img src=x onerror=window.__x=1>");
        await mi.PruefeKeinMarkupAusEinstellungenAsync();
        await mi.SpaltenseiteLiestKeineBreiterAlsDasFensterAsync(24);
    }

    private static async Task WarteAufAsync(Spalteneinstellen welt, int spalte, string erwartet)
    {
        var stand = "";
        for (var versuch = 0; versuch < 50 && stand != erwartet; versuch++)
        {
            stand = await welt.Einrichten.Api.LiesEinstellungenAsync("entwicklung", welt.Einrichten.Mi, spalte);
            if (stand != erwartet)
            {
                await Task.Delay(100);
            }
        }

        Assert.That(stand, Is.EqualTo(erwartet));
    }

    // R00149 F0121, Artboard D0008 #spalten-einstellungen-live: eine fremde Änderung bei offenem Entwurf meldet die Seite höflich in der Statusregion; die eigene Änderung meldet nichts.
    // Der Entwurf ist hier ein ungültiger Wert (er wird nie gesendet und bleibt), später ein Text im fokussierten Feld (wer das Fenster nicht verlässt, committet ihn nicht).
    [Test]
    public async Task Wenn_eine_andere_Person_bei_offenem_Entwurf_etwas_aendert_dann_nennt_die_Seite_Feld_und_Wert_und_der_Entwurf_bleibt_waehrend_die_eigene_Aenderung_schweigt()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        var erledigt = await welt.Einrichten.IdAsync("Erledigt");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        await mi.WipFeld("Erledigt").FillAsync("0");
        await mi.WipFeld("Erledigt").PressAsync("Enter");
        await Expect(mi.Feldmeldungen("Erledigt").First).ToHaveTextAsync("Gib eine ganze Zahl von 1 bis 9999 ein oder lass das Feld leer.");

        var lesungen = mi.Boardlesungen("entwicklung");
        await mi.WaehleFarbeAsync("In Arbeit", "Grün");
        await WarteBisEsNachgelesenHatAsync(mi, lesungen + 1);
        await Expect(mi.Farboption("In Arbeit", "Grün")).ToBeCheckedAsync();
        await Expect(mi.SpaltenStatus).ToHaveTextAsync("", new() { Timeout = 3000 });

        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"farbe":"teal"}""");
        await Expect(mi.SpaltenStatus).ToHaveTextAsync("Die Farbe von „In Arbeit“ ist jetzt Petrol. Dein Entwurf bleibt erhalten.");
        await Expect(mi.SpaltenStatus).ToHaveAttributeAsync("role", "status");
        await Expect(mi.WipFeld("Erledigt")).ToHaveValueAsync("0");

        await mi.NotizFeld("Erledigt").PressSequentiallyAsync("Entwurf bleibt");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"wipGrenze":5}""");
        await Expect(mi.SpaltenStatus).ToHaveTextAsync("Die WIP-Grenze von „In Arbeit“ ist jetzt 5. Dein Entwurf bleibt erhalten.");
        await Expect(mi.NotizFeld("Erledigt")).ToHaveValueAsync("Entwurf bleibt");
        await Expect(mi.NotizFeld("Erledigt")).ToBeFocusedAsync();

        // Die Zeile wurde neu gezeichnet: die Eingabetaste sendet den Entwurf trotzdem (das neue Feld kennt für den schon geschriebenen Text kein „change“).
        await mi.NotizFeld("Erledigt").PressAsync("Enter");
        await WarteAufAsync(welt, erledigt, "-|Entwurf bleibt|-|-|0");
    }

    // Die eigene Änderung erzeugt keinen Fremdhinweis: der Nachlesende der Ausgangsseite ist nachweislich durchgelaufen (Positivkontrolle), bevor die Meldung geprüft wird.
    private static async Task WarteBisEsNachgelesenHatAsync(KanbanE.AcceptanceTests.Treiber.Anmeldeseite seite, int lesungen)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (seite.Boardlesungen("entwicklung") < lesungen)
        {
            Assert.That(frist.IsCancellationRequested, Is.False, "die Seite las nicht nach");
            await Task.Delay(50, CancellationToken.None);
        }
    }
}
