using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// B0621 (R00052 K1–K5 im Browser, D0015): nur Browser-Eigenes — Einstieg je Rolle, Wortlaut und Reihenfolge der Warnung, Fokus,
// Esc und Abbrechen ohne Anfrage, verworfene Bestätigung, Doppelklick gegen verzögerten Server, Meldungen am Feld, Fremdtext.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelAendernImBrowserTests
{
    private const string Fremdtext = "<img src=x onerror=\"window.__x=1\">";

    [TestCase("person.ausgetauscht", "Unter diesem Kürzel gibt es jetzt eine andere Person. Lade die Liste neu, bevor du ein Kürzel änderst.")]
    [TestCase("anwendung.ausgetauscht", "Die Änderung konnte nicht bestätigt werden. Lade die Liste neu, bevor du es erneut versuchst.")]
    public async Task R00085_Wenn_der_Wechsel_abgewiesen_wird_dann_zeigt_der_Dialog_die_Meldung_seines_Ziels(string code, string meldung)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        var stand = await welt.StandDerFolgenAsync("pk", "pko");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();
        await dialog.MeldeAusgetauschtesZielAsync(code);

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync(meldung);
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        await Expect(dialog.FolgenPruefen).ToBeHiddenAsync();
        await Expect(dialog.Dialogmeldung).ToBeFocusedAsync();
        await Expect(dialog.ListeNeuLaden).ToBeEnabledAsync();
        await dialog.ListeNeuLaden.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(dialog.ZeilenaktionDerPerson("pk")).ToBeVisibleAsync();
        Assert.That(dialog.Wechselanfragen, Is.EqualTo(1));
        Assert.That(dialog.StandDerLetztenBestaetigung, Is.EqualTo(stand));
    }

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task K1_K2_Wenn_der_Superadmin_pk_nach_der_Warnung_bestaetigt_in_pko_aendert_dann_meldet_die_Statuszeile_und_der_Fokus_steht_auf_der_Zeile(
        bool dunkel, int breite)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenDerAgentPkMitZustaendigkeitenUndErwaehnungenAsync();
        await using var browser = await welt.ImBrowserAsync(true, dunkel, breite);
        var personen = browser.Personen;
        var dialog = browser.Kuerzel;
        await personen.OeffneUeberKontomenueAsync();

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await Expect(dialog.Dialog).ToBeVisibleAsync();
        await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
        await Expect(dialog.Personenzeile).ToHaveTextAsync("Prüfagent · Bisheriges Kürzel: pk");
        await dialog.PruefeFolgenAsync("pko");

        await Expect(dialog.Folgenueberschrift).ToBeFocusedAsync();
        await Expect(dialog.Folgensaetze).ToHaveTextAsync(new[]
        {
            "Läuft ins Leere: Agenten und Skripte mit „X-KanbanE-Wer: pk“, Adressen und Lesezeichen mit „pk“, Schnelleingaben und Filter mit „@pk“.",
            "Folgt ohne Zutun: 2 Zuständigkeiten, Rechte, API-Keys und Verlauf.",
            "Bleibt als Text stehen: Erwähnungen von @pk in 2 Aufgaben und 1 Info-Bereich."
        });
        await Expect(dialog.Sperre).ToHaveTextAsync("„pk“ wird nie wieder frei, auch nicht für „Prüfagent“.");
        await Expect(dialog.KuerzelAendern).ToBeDisabledAsync();
        Assert.That(dialog.Wechselanfragen, Is.Zero);
        await dialog.Bestaetigung.CheckAsync();
        await Expect(dialog.KuerzelAendern).ToBeEnabledAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(personen.Status).ToHaveTextAsync("„Prüfagent“ heißt jetzt pko.");
        await Expect(personen.ZeileMitName("Prüfagent").Locator(".personen-kuerzel bdi")).ToHaveTextAsync("pko");
        await Expect(dialog.Zeilenaktion("Prüfagent")).ToBeFocusedAsync();
        Assert.That((dialog.Pruefanfragen, dialog.Wechselanfragen), Is.EqualTo((1, 1)));
    }

    [Test]
    public async Task K3_Wenn_nach_der_Warnung_das_Kuerzel_geaendert_oder_mit_Esc_und_Abbrechen_geschlossen_wird_dann_sendet_nichts_und_der_Fokus_kehrt_zurueck()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();
        var zeilenaktion = dialog.Zeilenaktion("Prüfagent");

        await zeilenaktion.ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.NeuesKuerzel.PressSequentiallyAsync("x");
        await Expect(dialog.Folgen).ToBeHiddenAsync();
        await Expect(dialog.Bestaetigung).ToBeHiddenAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        await Expect(dialog.FolgenPruefen).ToBeVisibleAsync();
        await browser.Personen.DrueckeAsync("Escape");
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(zeilenaktion).ToBeFocusedAsync();

        await zeilenaktion.ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.Abbrechen.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(zeilenaktion).ToBeFocusedAsync();

        Assert.That((dialog.Pruefanfragen, dialog.Wechselanfragen), Is.EqualTo((2, 0)), "Positivkontrolle: zweimal geprüft, nie gewechselt");
        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Has.Count.EqualTo(1));
    }

    [TestCase("mi", "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.")]
    [TestCase("PKO", "Das Kürzel braucht 1 bis 8 Kleinbuchstaben oder Ziffern (a–z, 0–9).")]
    [TestCase("pk", "Das neue Kürzel ist mit dem bisherigen identisch.")]
    public async Task K4_Wenn_das_neue_Kuerzel_abgewiesen_wird_dann_steht_die_Meldung_in_Worten_am_Feld_und_die_Eingabe_bleibt(string neu, string meldung)
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await dialog.PruefeFolgenAsync(neu);

        await Expect(dialog.Feldfehler).ToHaveTextAsync(meldung);
        await Expect(dialog.NeuesKuerzel).ToHaveValueAsync(neu);
        await Expect(dialog.NeuesKuerzel).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
        await Expect(dialog.Folgen).ToBeHiddenAsync();
        Assert.That(dialog.Wechselanfragen, Is.Zero);
    }

    [Test]
    public async Task O4_Wenn_Kuerzel_aendern_bei_verzoegertem_Server_doppelt_geklickt_wird_dann_geht_genau_ein_Wechsel_hinaus()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();
        await dialog.VerzoegereWechselAsync(1500);

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KlickeKuerzelAendernZweimalSofortAsync();
        await browser.Personen.DrueckeAsync("Escape");

        await Expect(browser.Personen.Status).ToHaveTextAsync("„Prüfagent“ heißt jetzt pko.");
        Assert.That(dialog.Wechselanfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task O2_Wenn_der_Name_Markup_enthaelt_dann_stehen_Dialog_Warnung_und_Statuszeile_als_Text()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "bild", Fremdtext);
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();

        await dialog.Zeilenaktion(Fremdtext).ClickAsync();
        await Expect(dialog.Personenzeile).ToHaveTextAsync($"{Fremdtext} · Bisheriges Kürzel: bild");
        await dialog.PruefeFolgenAsync("bildx");
        await Expect(dialog.Sperre).ToHaveTextAsync($"„bild“ wird nie wieder frei, auch nicht für „{Fremdtext}“.");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(browser.Personen.Status).ToHaveTextAsync($"„{Fremdtext}“ heißt jetzt bildx.");
        Assert.That(await dialog.FremdtextAusgefuehrtAsync(), Is.Null);
    }

    [Test]
    public async Task K2_Wenn_ein_Mensch_mit_Benutzer_ohne_Folgen_gewaehlt_wird_dann_folgt_ohne_Zutun_zuerst_und_Anmeldung_bleibt()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();

        await dialog.ZeilenaktionDerPerson("jb").ClickAsync();
        await dialog.PruefeFolgenAsync("jbx");

        await Expect(dialog.Folgensaetze).ToHaveTextAsync(new[]
        {
            "Keine Zuständigkeiten.",
            "Keine Erwähnungen von @jb gefunden.",
            "Läuft ins Leere: Agenten und Skripte mit „X-KanbanE-Wer: jb“, Adressen und Lesezeichen mit „jb“, Schnelleingaben und Filter mit „@jb“.",
            "Anmeldename und Passwort bleiben unverändert."
        });
    }

    [Test]
    public async Task K5_Wenn_mi_die_Personen_oeffnet_dann_bietet_keine_Zeile_Kuerzel_aendern_an_und_der_Superadmin_sieht_es_an_jeder()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Mi, "entw", "Entwickler");
        await using var mi = await welt.ImBrowserAsync(false);
        await mi.Personen.OeffneUeberKontomenueAsync();
        await Expect(mi.Personen.Zeilen).ToHaveCountAsync(4);

        await Expect(mi.Personen.Seite.GetByText("Kürzel ändern")).ToHaveCountAsync(0);
        await Expect(mi.Kuerzel.AlleZeilenaktionen).ToHaveCountAsync(0);
        await Expect(mi.Kuerzel.Aktionsspaltenkopf).ToBeVisibleAsync();
        await Expect(mi.Zustand.AlleZustandsaktionen).ToHaveCountAsync(1);
        Assert.That(mi.Kuerzel.Pruefanfragen, Is.Zero);

        await using var superadmin = await welt.ImBrowserAsync(true);
        await superadmin.Personen.OeffneUeberKontomenueAsync();
        await Expect(superadmin.Personen.Zeilen).ToHaveCountAsync(4);
        await Expect(superadmin.Kuerzel.AlleZeilenaktionen).ToHaveCountAsync(4);
        await Expect(superadmin.Kuerzel.Aktionsspaltenkopf).ToBeVisibleAsync();
    }

    [Test]
    public async Task Wenn_der_Wechsel_ohne_Antwort_abbricht_dann_fordert_der_Dialog_zum_Neuladen_auf_und_sendet_nicht_erneut()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();
        await dialog.BrichWechselAbAsync();

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync("Die Änderung konnte nicht bestätigt werden. Lade die Liste neu, bevor du es erneut versuchst.");
        await Expect(dialog.Dialogmeldung).ToBeFocusedAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        await dialog.ListeNeuLaden.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(dialog.Zeilenaktion("Prüfagent")).ToBeFocusedAsync();
        Assert.That(dialog.Wechselanfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Superadmin_eine_Person_anlegen_will_dann_nennt_der_Hinweis_die_Folgen_statt_nicht_aenderbar()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        await browser.Personen.OeffneUeberKontomenueAsync();

        await browser.Personen.OeffneAnlegenAsync();

        await Expect(browser.Kuerzel.HinweisBeimAnlegenEinerPerson).ToHaveTextAsync("Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.");
    }
}
