using KanbanE.AcceptanceTests.Testsprache.Boards;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 F0121 (I0076, PO #76 Artboard-Freigabe 1–3): die drei Hinweistexte unter WIP-Grenze, Eigentümer und Datums-Trenner jeder Spalte — Abtastung über alle Spalten × drei Felder
// (4 × 3 = 12 Paare): der Hinweis steht da, das Feld nennt ihn als zugängliche Beschreibung, und bei 360 px bricht er um, ohne waagrecht zu scrollen oder Text abzuschneiden.
public sealed partial class SpalteneinstellungenImBrowserTests
{
    private const string HinweisWip = "So viele Karten sollen höchstens in der Spalte liegen. Leer = keine Grenze.";
    private const string HinweisEigentuemer = "Mensch: Agenten nehmen keine Karten aus dieser Spalte. – = kein Eigentümer.";
    private const string HinweisTrenner = "An: zwischen den Karten stehen Heute, Gestern oder das Datum.";

    [TestCase(1120)]
    [TestCase(360)]
    public async Task Wenn_die_Seite_die_vier_Spalten_zeigt_dann_nennt_jedes_der_drei_Felder_seinen_Hinweis_als_Beschreibung_und_der_Hinweis_bricht_um(int breite)
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"wipGrenze":3,"eigentuemer":"human","datumstrenner":true}""");
        Assert.That((await welt.Einrichten.Api.LegeAnAsync("entwicklung", welt.Einrichten.Mi, """{"name":"Blockiert"}""")).Status, Is.EqualTo(201));
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi", breite: breite);
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        var paare = 0;
        foreach (var spalte in new[] { "Zu erledigen", "In Arbeit", "Erledigt", "Blockiert" })
        {
            foreach (var (feld, hinweis) in new[]
                     {
                         (mi.WipFeld(spalte), HinweisWip), (mi.EigentuemerFeld(spalte), HinweisEigentuemer), (mi.TrennerSchalter(spalte), HinweisTrenner)
                     })
            {
                var beschreibung = await mi.BeschreibungDesFeldesAsync(feld);
                Assert.That(beschreibung, Does.Contain(hinweis), $"{spalte}: das Feld nennt den Hinweis als Beschreibung");
                Assert.That(await mi.HinweisBrichtUmAsync(feld, hinweis), Is.True, $"{spalte}: der Hinweis ist ganz sichtbar (kein abgeschnittener Text, kein waagrechter Überlauf)");
                paare++;
            }
        }

        Assert.That(paare, Is.EqualTo(12), "Positivkontrolle: 4 Spalten × 3 Felder");
        Assert.That(await mi.SeiteScrolltWaagrechtAsync(), Is.False);
        Assert.That(await mi.Seitentext(), Does.Not.Contain("So viele Karten sollen höchstens in der Spalte liegen. Leer = keine Grenze.Leer"), "kein doppelter Hinweis");
    }
}
