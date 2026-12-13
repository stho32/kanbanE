using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00129 F0094 (I0079): die Seite „Einrichten · Termine“ im Browser — Liste mit „Vergangen“, Anlegen mit Meldungen am Feld, Ändern gegen eine zweite Sitzung, Entfernen mit Rückfrage,
// Nachladen ohne Neuladen, Fremdtext als Text, Recht, 360 px. Die Wortlaute sind die des freigegebenen Artboards D0008.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class BoardterminImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_Termine_pflegt_dann_zeigt_die_Seite_Liste_Fehler_am_Feld_und_die_Rueckfrage_und_eine_zweite_Sitzung_aendert_ohne_Neuladen()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        Assert.That((await welt.SetzeAsync("Release", "2026-12-15")).Status, Is.EqualTo(201));
        Assert.That((await welt.SetzeAsync("Review", "2000-12-01", "teal", "durchgezogen", "duenn")).Status, Is.EqualTo(201));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");

        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieTermineAsync(("Review", "01.12.2000", true), ("Release", "15.12.2026", false));

        await mi.OeffnetDasFormularZumAnlegenAsync();
        await mi.FuelltDasTerminformularAsync("<b>x</b>", "31.02.2026", "blue", "gepunktet", "dick");
        await mi.SiehtDieLinienprobeAsync("dotted", "4px");
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDenFeldfehlerAsync("datum", "Gib ein gültiges Datum zwischen 01.01.2000 und 31.12.2100 ein (TT.MM.JJJJ).");
        await mi.FuelltDasTerminformularAsync("<b>x</b>", "31.12.2026", "blue", "gepunktet", "dick");
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDieTermineAsync(("Review", "01.12.2000", true), ("Release", "15.12.2026", false), ("<b>x</b>", "31.12.2026", false));
        await mi.SiehtKeinEingefuegtesElementAusDemNamenAsync();

        await mi.OeffnetDasFormularZumAnlegenAsync();
        await mi.FuelltDasTerminformularAsync("RELEASE", "01.01.2027", "red", "durchgezogen", "mittel");
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDenFeldfehlerAsync("name", "Diesen Namen gibt es auf diesem Board schon. Wähle einen anderen.");
        await mi.FuelltDasTerminformularAsync("Abnahme", "01.01.2027", "red", "durchgezogen", "mittel");
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDieTermineAsync(("Review", "01.12.2000", true), ("Release", "15.12.2026", false), ("<b>x</b>", "31.12.2026", false), ("Abnahme", "01.01.2027", false));

        // Zweite Sitzung ändert den Termin „Release“ über die API: die Liste folgt ohne Neuladen.
        var release = (await welt.LiesAsync()).Inhalt;
        var id = System.Text.Json.JsonDocument.Parse(release).RootElement.GetProperty("termine").EnumerateArray().Single(termin => termin.GetProperty("name").GetString() == "Release").GetProperty("id").GetInt32();
        Assert.That((await welt.AendereAsync(id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1)).Status, Is.EqualTo(200));
        await mi.SiehtDieTermineAsync(("Review", "01.12.2000", true), ("Release", "19.12.2026", false), ("<b>x</b>", "31.12.2026", false), ("Abnahme", "01.01.2027", false));

        // Ändern mit dem Stand, den der Mensch beim Öffnen sah, gegen eine inzwischen geänderte Zeile: der Entwurf bleibt, „Neuen Stand laden“ ersetzt ihn.
        await mi.KlicktAendernAsync("Release");
        await mi.FuelltDasTerminformularAsync("Release", "20.12.2026", "red", "gestrichelt", "dick");
        Assert.That((await welt.AendereAsync(id, "Release", "2026-12-21", "red", "gestrichelt", "dick", 2)).Status, Is.EqualTo(200));
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDenVeraltetHinweisMitNeuemStandAsync();
        await mi.LaedtDenNeuenStandAsync("21.12.2026");
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDieTermineAsync(("Review", "01.12.2000", true), ("Release", "21.12.2026", false), ("<b>x</b>", "31.12.2026", false), ("Abnahme", "01.01.2027", false));

        // Entfernen: Rückfrage mit Startfokus auf „Abbrechen“; Abbrechen sendet nichts, danach entfernt die Bestätigung.
        await mi.KlicktEntfernenAsync("Review");
        await mi.SiehtDieEntfernenRueckfrageAsync("Review", "01.12.2000");
        await mi.BrichtDieEntfernenRueckfrageAbAsync("Review");
        Assert.That((await welt.LiesAsync()).Inhalt, Does.Contain("Review"));
        await mi.KlicktEntfernenAsync("Review");
        await mi.BestaetigtDasEntfernenDesTerminsAsync();
        await mi.SiehtDieTermineAsync(("Release", "21.12.2026", false), ("<b>x</b>", "31.12.2026", false), ("Abnahme", "01.01.2027", false));
    }

    [Test]
    public async Task Wenn_Jb_ohne_Administratorrecht_die_Adresse_oeffnet_dann_steht_Kein_Recht_und_Mi_sieht_die_Seite_auch_bei_360_px_ohne_Ueberlauf()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        await using (var jb = await welt.ImBrowserAufEntwicklungAsync("jb"))
        {
            await jb.OeffneTermineUeberDieAdresseOhneRechtAsync("entwicklung");
            await jb.SiehtKeinRechtFuerDieTermineAsync();
        }

        await using var schmal = await welt.ImBrowserAufEntwicklungAsync("mi", dunkel: true, breite: 360);
        await schmal.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await schmal.SiehtDenLeerzustandAsync();
        await schmal.SiehtDieSeiteInDerBreiteAsync();
    }
}
