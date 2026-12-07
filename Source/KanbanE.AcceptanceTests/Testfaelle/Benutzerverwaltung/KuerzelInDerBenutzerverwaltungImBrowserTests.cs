using KanbanE.AcceptanceTests.Testsprache.Personen;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// B0625, B0626 (R00052 K6, D0004): die Liste erkennt den Superadmin am Feld istSuperadmin; jede aktive Zeile bietet „Kürzel ändern“
// mit demselben Dialog wie die Personenseite; der Verlauf nennt den Wechsel. Mutant „Erkennung am Kürzel sa“: root bekäme „Löschen“.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelInDerBenutzerverwaltungImBrowserTests
{
    [Test]
    public async Task R00085_Wenn_die_Bestaetigung_abgewiesen_wird_dann_meldet_auch_die_Benutzerverwaltung_eine_andere_Person()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        var stand = await welt.StandDerFolgenAsync("jb", "jbx");
        await using var browser = await welt.ImBrowserAsync(true);
        var benutzer = browser.Benutzer;
        var dialog = browser.Kuerzel;
        await benutzer.OeffneUeberKontoUndNavigationAsync();
        await dialog.MeldeAusgetauschtesZielAsync("person.ausgetauscht");

        await benutzer.ZeileVon("jb").Locator("button[data-aktion=kuerzel]").ClickAsync();
        await dialog.PruefeFolgenAsync("jbx");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync("Unter diesem Kürzel gibt es jetzt eine andere Person. Lade die Liste neu, bevor du ein Kürzel änderst.");
        await Expect(dialog.Dialogmeldung).ToBeFocusedAsync();
        await Expect(dialog.ListeNeuLaden).ToBeEnabledAsync();
        await dialog.ListeNeuLaden.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(benutzer.ZeileVon("jb")).ToBeVisibleAsync();
        Assert.That(dialog.Wechselanfragen, Is.EqualTo(1));
        Assert.That(dialog.StandDerLetztenBestaetigung, Is.EqualTo(stand));
    }

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task K6_Wenn_sa_root_heisst_dann_bietet_root_weder_Passwort_noch_Loeschen_und_jb_wechselt_ueber_den_Dialog_mit_Verlauf(bool dunkel, int breite)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        Assert.That((await welt.LegeBenutzerAnAsync("ab", "ab")).Status, Is.EqualTo(201));
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("sa", "root", "Superadmin");
        await using var browser = await welt.ImBrowserAsync(true, dunkel, breite);
        var benutzer = browser.Benutzer;
        var dialog = browser.Kuerzel;

        await benutzer.OeffneAdresseAsync(Treiber.Benutzermaske.Listenroute);
        await Expect(benutzer.Liste).ToBeVisibleAsync();

        await Expect(benutzer.ZeileVon("root").Locator("button[data-aktion]")).ToHaveCountAsync(2);
        await Expect(benutzer.ZeileVon("root").Locator("button[data-aktion=kuerzel]")).ToHaveCountAsync(1);
        await Expect(benutzer.ZeileVon("root").Locator("button[data-aktion=loeschen]")).ToHaveCountAsync(0);
        await Expect(benutzer.PasswortSetzenKnopf("root")).ToHaveCountAsync(0);
        foreach (var kuerzel in new[] { "jb", "ab", "mi" })
        {
            await Expect(benutzer.ZeileVon(kuerzel).Locator("button[data-aktion]")).ToHaveCountAsync(4);
        }

        await benutzer.ZeileVon("jb").Locator("button[data-aktion=kuerzel]").ClickAsync();
        await Expect(dialog.Dialog).ToBeVisibleAsync();
        await dialog.PruefeFolgenAsync("jbx");
        await Expect(dialog.Folgensaetze.Last).ToHaveTextAsync("Anmeldename und Passwort bleiben unverändert.");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(benutzer.Erfolg).ToHaveTextAsync("„Testbenutzer“ heißt jetzt jbx.");
        await Expect(benutzer.ZeileVon("jbx").Locator("button[data-aktion=kuerzel]")).ToBeFocusedAsync();
        await benutzer.OeffneVerlaufAsync("jbx");
        await Expect(benutzer.Verlaufszeilen.First).ToContainTextAsync("Kürzel geändert: jb → jbx");
        await Expect(benutzer.Verlaufszeilen.First).ToContainTextAsync("Superadmin (root)");
        Assert.That(dialog.Wechselanfragen, Is.EqualTo(1));
    }

    // Review-Befund (Sollte): die Rechte-Seite zeigt im Kopf das eigene Kürzel; nach dem Wechsel des eigenen Kürzels ohne Neuladen das neue.
    [Test]
    public async Task Wenn_der_Superadmin_sein_eigenes_Kuerzel_aendert_dann_zeigt_die_Rechte_Seite_im_Kopf_sofort_das_neue()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var benutzer = browser.Benutzer;
        var dialog = browser.Kuerzel;
        await benutzer.OeffneUeberKontoUndNavigationAsync();
        await benutzer.ZeileVon("sa").Locator("button[data-aktion=kuerzel]").ClickAsync();
        await dialog.PruefeFolgenAsync("z9");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();
        await Expect(benutzer.Erfolg).ToHaveTextAsync("„Superadmin“ heißt jetzt z9.");

        await browser.Rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");

        await Expect(browser.Rechte.Bereich).ToBeVisibleAsync();
        await Expect(browser.Rechte.Kontoname).ToHaveTextAsync("z9");
        await Expect(browser.Rechte.Kontoknopf).ToHaveAttributeAsync("aria-label", "Konto von z9");
    }

    // Bestandsregel (Personenseite, B0621): der Name der Person steht als vorgelesener Text im Knopf, nie in einem Attribut.
    [Test]
    public async Task Wenn_die_Benutzerliste_steht_dann_traegt_jede_Zeilenaktion_den_Namen_als_vorgelesenen_Text_und_kein_aria_label()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var benutzer = browser.Benutzer;
        await benutzer.OeffneUeberKontoUndNavigationAsync();

        await Expect(benutzer.ZeileVon("jb").Locator("button")).ToHaveCountAsync(4);
        await Expect(benutzer.Zeilen.Locator("button[aria-label]")).ToHaveCountAsync(0);
        foreach (var aktion in new[] { "Kürzel ändern", "Passwort setzen", "Verlauf", "Löschen" })
        {
            await Expect(benutzer.ZeileVon("jb").GetByRole(AriaRole.Button, new() { Name = $"{aktion} · Testbenutzer", Exact = true })).ToHaveCountAsync(1);
        }
    }

    [Test]
    public async Task Wenn_der_Superadmin_einen_Benutzer_anlegen_will_dann_nennt_der_Hinweis_die_Folgen_statt_nicht_aenderbar()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        await browser.Benutzer.OeffneUeberKontoUndNavigationAsync();

        await browser.Benutzer.OeffneAnlegenAsync();

        await Expect(browser.Kuerzel.HinweisBeimAnlegenEinesBenutzers).ToHaveTextAsync("Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.");
    }

    // Nacharbeit 3 (R00052 US-3, Entwicklertest 202-entwicklertester-1): die Meldung am Kürzelfeld des Anlegens nennt frühere Kürzel,
    // gleich für ein abgelöstes (pk) und ein aktuell vergebenes Kürzel (pko); Eingaben bleiben, das Passwortfeld ist leer, es entsteht kein Benutzer.
    [TestCase("pk")]
    [TestCase("pko")]
    public async Task US3_Wenn_beim_Benutzeranlegen_ein_vergebenes_oder_abgeloestes_Kuerzel_gewaehlt_wird_dann_nennt_die_Meldung_am_Kuerzelfeld_auch_fruehere_Kuerzel(string kuerzel)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pko", "Prüfagent");
        await using var browser = await welt.ImBrowserAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneUeberKontoUndNavigationAsync();

        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("neuer", kuerzel, "Neuer Benutzer", "ein-sehr-langes-passwort-1");
        await maske.KlickeAnlegenAsync();

        await Expect(maske.Feldfehler("kuerzel")).ToHaveTextAsync("Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben. Gehört das Kürzel einem Menschen ohne Anmeldung, richte die Anmeldung in seiner Zeile mit „Anmeldung einrichten“ ein.");
        await Expect(maske.Feld("kuerzel")).ToHaveValueAsync(kuerzel);
        await Expect(maske.Feld("anmeldename")).ToHaveValueAsync("neuer");
        await Expect(maske.Passwortfeld).ToHaveValueAsync("");
    }
}
