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

    // Befund Muss (code-/ux-reviewer 79, Datenverlust): eine Rückfrage zum Entfernen gilt dem Stand, den der Mensch sah — nach einer Änderung durch eine zweite Sitzung entfernt sie nichts.
    [Test]
    public async Task Wenn_eine_zweite_Sitzung_den_Termin_aendert_waehrend_die_Rueckfrage_offen_ist_dann_schliesst_die_Seite_die_Rueckfrage_und_entfernt_erst_eine_neue_Bestaetigung()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        var id = System.Text.Json.JsonDocument.Parse((await welt.SetzeAsync("Release", "2026-12-15")).Inhalt).RootElement.GetProperty("id").GetInt32();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieTermineAsync(("Release", "15.12.2026", false));

        await mi.KlicktEntfernenAsync("Release");
        await mi.SiehtDieEntfernenRueckfrageAsync("Release", "15.12.2026");
        Assert.That((await welt.AendereAsync(id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1)).Status, Is.EqualTo(200));

        await mi.SiehtDieTermineAsync(("Release", "19.12.2026", false));
        await mi.SiehtDieGeschlosseneRueckfrageMitHinweisAufDenGeaendertenTerminAsync();
        Assert.That((await welt.LiesAsync()).Inhalt, Does.Contain("2026-12-19"), "der geänderte Termin steht noch");

        // Gegenprobe: eine neue Bestätigung des aktuellen Stands entfernt.
        await mi.KlicktEntfernenAsync("Release");
        await mi.SiehtDieEntfernenRueckfrageAsync("Release", "19.12.2026");
        await mi.BestaetigtDasEntfernenDesTerminsAsync();
        await mi.SiehtDenLeerzustandAsync();
        Assert.That((await welt.LiesAsync()).Inhalt, Is.EqualTo("""{"termine":[]}"""));
    }

    // Kommt die Bestätigung vor der Antwort der Lesung an (der Mensch sieht noch den alten Stand), lehnt der Server das Entfernen ab: 409, die Seite sagt es und zeigt den neuen Stand.
    [Test]
    public async Task Wenn_die_Rueckfrage_mit_dem_alten_Stand_bestaetigt_wird_dann_lehnt_der_Server_ab_und_die_Seite_zeigt_den_neuen_Stand_mit_Hinweis()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        var id = System.Text.Json.JsonDocument.Parse((await welt.SetzeAsync("Release", "2026-12-15")).Inhalt).RootElement.GetProperty("id").GetInt32();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieTermineAsync(("Release", "15.12.2026", false));
        var haltung = await mi.HaeltDieLesungDerTermineAnAsync();

        await mi.KlicktEntfernenAsync("Release");
        await mi.SiehtDieEntfernenRueckfrageAsync("Release", "15.12.2026");
        Assert.That((await welt.AendereAsync(id, "Release", "2026-12-19", "red", "gestrichelt", "dick", 1)).Status, Is.EqualTo(200));
        await mi.WartetAufDieAngehalteneLesungAsync(haltung);
        await mi.BestaetigtDasEntfernenDesTerminsAsync();
        await Task.Delay(400);
        Assert.That((await welt.LiesAsync()).Inhalt, Does.Contain("2026-12-19"), "der Server hat den geänderten Termin nicht entfernt");

        haltung.Gib();
        await mi.SiehtDieTermineAsync(("Release", "19.12.2026", false));
        await mi.SiehtDenHinweisDassDerTerminNichtEntferntWurdeAsync();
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

    // R00129 Kriterium „144 Kombinationen“: die Vorschau hat für jede Wahl aus 16 Farben, 3 Linien und 3 Stärken ihre eigene Darstellung, und die Linienarten unterscheiden sich auch ohne Farbe.
    [Test]
    public async Task Wenn_die_Vorschau_jede_der_144_Kombinationen_zeigt_dann_hat_jede_eine_eigene_Darstellung_und_die_Linienarten_unterscheiden_sich_auch_ohne_Farbe()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.OeffnetDasFormularZumAnlegenAsync();

        await mi.ZeigtJedeKombinationAusFarbeLinieUndStaerkeEineEigeneDarstellungAsync();
    }

    // R00129 Kriterium „20 Termine“: bei 20 entfällt „Termin anlegen“ und die Seite nennt die Grenze; hat ein anderer Administrator den 20. gerade gesetzt, sagt die Seite es nach dem Speichern und zeigt den neuen Stand.
    [Test]
    public async Task Wenn_20_Termine_bestehen_dann_bietet_die_Seite_kein_Anlegen_an_und_ein_Wettlauf_um_den_20_endet_mit_Meldung_und_neuem_Stand()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        for (var nr = 1; nr <= 19; nr++)
        {
            Assert.That((await welt.SetzeAsync($"Termin {nr:00}", "2026-12-20")).Status, Is.EqualTo(201));
        }

        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDasAnlegenWiederAngebotenAsync(19);

        await mi.OeffnetDasFormularZumAnlegenAsync();
        await mi.FuelltDasTerminformularAsync("Zu viel", "21.12.2026", "blue", "gepunktet", "dick");
        Assert.That((await welt.SetzeAsync("Termin 20", "2026-12-20")).Status, Is.EqualTo(201), "ein anderer Administrator setzt den 20. Termin");
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDieMeldungUeberDenInzwischenVollenStandAsync();
        await mi.SiehtDenHinweisAufDieGrenzeStattDesAnlegensAsync(20);
        var stand = System.Text.Json.JsonDocument.Parse((await welt.LiesAsync()).Inhalt).RootElement.GetProperty("termine");
        Assert.That(stand.GetArrayLength(), Is.EqualTo(20));
        Assert.That(stand.EnumerateArray().Select(termin => termin.GetProperty("name").GetString()), Does.Not.Contain("Zu viel"), "der 21. Termin wurde nicht geschrieben");

        // Öffnet sie die Seite bei 20 Terminen, ist von Anfang an kein Anlegen da; ein entfernter Termin bringt es live zurück.
        await using var neu = await welt.ImBrowserAufEntwicklungAsync("mi");
        await neu.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await neu.SiehtDenHinweisAufDieGrenzeStattDesAnlegensAsync(20);
        var id = stand.EnumerateArray().First().GetProperty("id").GetInt32();
        Assert.That((await welt.EntferneAsync(id)).Status, Is.EqualTo(204));
        await neu.SiehtDasAnlegenWiederAngebotenAsync(19);
    }

    // R00129 Kriterium „Senden einmal“: solange die Antwort aussteht, ändert sich die Liste nicht und ein zweites Speichern (Doppelklick, Eingabetaste, weiterer Klick) sendet nichts — beim Anlegen und beim Ändern.
    [Test]
    public async Task Wenn_Mi_speichert_und_die_Antwort_aussteht_dann_sendet_Doppelklick_und_Eingabetaste_nichts_ein_zweites_Mal_beim_Anlegen_und_beim_Aendern()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        Assert.That((await welt.SetzeAsync("Release", "2026-12-15")).Status, Is.EqualTo(201));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieTermineAsync(("Release", "15.12.2026", false));
        var anhaltung = await mi.HaeltDasSpeichernDerTermineAnAsync();

        await mi.OeffnetDasFormularZumAnlegenAsync();
        await mi.FuelltDasTerminformularAsync("Einmal", "20.12.2026", "blue", "gepunktet", "dick");
        await mi.SendetDasTerminformularAsync();
        await mi.WartetAufDieErsteAnfrageAsync(anhaltung);
        await mi.DieSeiteSendetBisZurAntwortKeinZweitesMalAsync(anhaltung, 1, "Einmal");
        Assert.That(await TermineMitNamenAsync(welt, "Einmal"), Is.Zero, "die Anfrage hat den Server noch nicht erreicht");
        anhaltung.Gib();
        await mi.SiehtDieTermineAsync(("Release", "15.12.2026", false), ("Einmal", "20.12.2026", false));
        Assert.That(anhaltung.Anfragen, Is.EqualTo(1));
        Assert.That(await TermineMitNamenAsync(welt, "Einmal"), Is.EqualTo(1), "genau ein Termin „Einmal“");

        anhaltung.HalteNeu();
        await mi.KlicktAendernAsync("Einmal");
        await mi.FuelltDasTerminformularAsync("Einmal", "21.12.2026", "blue", "gepunktet", "dick");
        await mi.SendetDasTerminformularAsync();
        await mi.WartetAufDieErsteAnfrageAsync(anhaltung);
        await mi.DieSeiteSendetBisZurAntwortKeinZweitesMalAsync(anhaltung, 2, "Einmal");
        anhaltung.Gib();
        await mi.SiehtDieTermineAsync(("Release", "15.12.2026", false), ("Einmal", "21.12.2026", false));
        Assert.That(anhaltung.Anfragen, Is.EqualTo(1));
        var einmal = System.Text.Json.JsonDocument.Parse((await welt.LiesAsync()).Inhalt).RootElement.GetProperty("termine").EnumerateArray().Single(termin => termin.GetProperty("name").GetString() == "Einmal");
        Assert.That(einmal.GetProperty("version").GetInt32(), Is.EqualTo(2), "eine einzige Änderung");
    }

    // R00129 Kriterium „Tastatur“: bei 360 px, hell und dunkel, führt Tab durch Zeilen und Formular — jede Station im Fenster, mit sichtbarem Ring 4,5:1 —, Pfeiltasten wählen, die Eingabetaste speichert.
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Mi_die_Termine_bei_360_Pixel_nur_mit_der_Tastatur_bedient_dann_ist_alles_ohne_waagrechtes_Scrollen_erreichbar_und_der_Fokus_sichtbar(bool dunkel)
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        Assert.That((await welt.SetzeAsync("Release", "2026-12-15")).Status, Is.EqualTo(201));
        Assert.That((await welt.SetzeAsync("Review", "2000-12-01", "teal", "durchgezogen", "duenn")).Status, Is.EqualTo(201));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", dunkel, breite: 360);
        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieSeiteInDerBreiteAsync();

        await mi.DieTastaturFuehrtDurchDieZeilenMitSichtbaremFokusAsync();
        await mi.OeffnetDasFormularZumAnlegenMitDerTastaturAsync();
        await mi.SiehtDieSeiteInDerBreiteAsync();
        await mi.DieTastaturFuehrtDurchDasTerminformularMitSichtbaremFokusAsync();
        await mi.BedientDasFormularNurMitTastenAsync("Jahresende", "31.12.2026");
        await mi.SiehtDieTermineAsync(("Review", "01.12.2000", true), ("Release", "15.12.2026", false), ("Jahresende", "31.12.2026", false));
        await mi.SiehtDieSeiteInDerBreiteAsync();
        var jahresende = System.Text.Json.JsonDocument.Parse((await welt.LiesAsync()).Inhalt).RootElement.GetProperty("termine").EnumerateArray().Single(termin => termin.GetProperty("name").GetString() == "Jahresende");
        Assert.That(jahresende.GetProperty("farbe").GetString(), Is.EqualTo("rose"), "die Pfeiltaste hat die nächste Farbe gewählt");
    }

    // R00129 Kriterium „Kontrast“: jeder Text der Seite — Formular, Feldfehler, Hinweis auf die Grenze, „Vergangen“ — hält 4,5:1 in hell und beiden dunkeln bei 360 px.
    [Test]
    public async Task Wenn_Mi_die_Termine_bei_360_Pixel_ansieht_dann_haelt_jeder_Text_samt_Fehler_und_Hinweis_4_5_zu_1_in_hell_und_beiden_dunkeln()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();
        Assert.That((await welt.SetzeAsync("Release", "2026-12-15")).Status, Is.EqualTo(201));
        Assert.That((await welt.SetzeAsync("Review", "2000-12-01", "teal", "durchgezogen", "duenn")).Status, Is.EqualTo(201));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);
        await mi.OeffneTermineUeberDieAdresseAsync("entwicklung");
        await mi.OeffnetDasFormularZumAnlegenAsync();
        await mi.FuelltDasTerminformularAsync("Probe", "31.02.2026", "blue", "gepunktet", "dick");
        await mi.SendetDasTerminformularAsync();
        await mi.SiehtDenFeldfehlerAsync("datum", "Gib ein gültiges Datum zwischen 01.01.2000 und 31.12.2100 ein (TT.MM.JJJJ).");

        await mi.JederTextDerTermineHaelt45ZuEinInAllenThemenBei360PixelAsync("Termin anlegen", "1 bis 100 Zeichen. Jeder Name", "TT.MM.JJJJ · 01.01.2000 bis", "Gib ein gültiges Datum zwischen", "Vergangen", "Vorschau der Linie");

        await mi.BrichtDasFormularMitDerAbbrechenTasteAbAsync();
        for (var nr = 3; nr <= 20; nr++)
        {
            Assert.That((await welt.SetzeAsync($"Termin {nr:00}", "2026-12-20")).Status, Is.EqualTo(201));
        }

        await mi.SiehtDenHinweisAufDieGrenzeStattDesAnlegensAsync(20);
        await mi.JederTextDerTermineHaelt45ZuEinInAllenThemenBei360PixelAsync("Pro Board sind höchstens 20 Term", "Vergangen");
    }

    private static async Task<int> TermineMitNamenAsync(Boardtermine welt, string name) =>
        System.Text.Json.JsonDocument.Parse((await welt.LiesAsync()).Inhalt).RootElement.GetProperty("termine").EnumerateArray().Count(termin => termin.GetProperty("name").GetString() == name);
}
