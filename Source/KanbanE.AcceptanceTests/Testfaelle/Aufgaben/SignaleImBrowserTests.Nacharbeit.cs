using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit #110 nach dem UX-Review (M1–M4) und den Härtungen aus Code- und Security-Review: die Abnahme-Proben wörtlich als Browser-Tests.
public sealed partial class SignaleImBrowserTests
{
    private const string Neu = "Wartet auf Systemressourcen (neu)";
    private const string Geaendert = "Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.";
    private const string BeschreibungGeaendert = "Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.";
    private const string Umgekehrt = "אבג Rtl";

    public enum Ausloeser
    {
        Enter,
        Klick
    }

    [TestCase(Ausloeser.Enter)]
    [TestCase(Ausloeser.Klick)]
    public async Task M1_Wenn_mi_bei_zwei_Signalen_das_erste_zuruecknimmt_und_die_Antwort_dauert_dann_bleibt_der_Fokus_am_gesperrten_Ausloeser_und_geht_danach_zum_naechsten_Zuruecknehmen(
        Ausloeser weg)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "fragen");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "wartet");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.ZeigtAsync(Fragen, Wartet);
        await signale.VerzoegereAsync(1500);

        if (weg == Ausloeser.Enter)
        {
            await signale.NimmMitTastaturZurueckAsync(Fragen);
        }
        else
        {
            await signale.KlickeZuruecknehmenAsync(Fragen);
        }

        await signale.StatusAsync("Signal wird zurückgenommen …");
        Assert.That(await signale.ZuruecknehmenIstGesperrtAsync(Fragen), Is.True, "gesperrt, aber fokussierbar (aria-disabled)");
        Assert.That(await signale.AktivesElementAsync(), Is.Not.EqualTo("BODY"), "der Fokus fällt beim Senden nicht auf das Dokument");
        if (weg == Ausloeser.Enter)
        {
            await signale.FokusAufZuruecknehmenAsync(Fragen);
        }
        else
        {
            await signale.FokusAufZuruecknehmenOhneRingAsync(Fragen);
        }

        await signale.WarteAufAntwortAsync("DELETE");
        await signale.ZeigtAsync(Wartet);
        if (weg == Ausloeser.Enter)
        {
            await signale.FokusAufZuruecknehmenAsync(Wartet);
        }
        else
        {
            await signale.FokusAufZuruecknehmenOhneRingAsync(Wartet);
        }
    }

    [TestCase(Fragen, "fragen", Wartet, TestName = "M2_Menue_bleibt_offen_Fokus_wandert_von_der_gesetzten_ersten_Wahl_zur_naechsten")]
    [TestCase(Wartet, "wartet", Fragen, TestName = "M2_Menue_bleibt_offen_Fokus_wandert_von_der_gesetzten_letzten_Wahl_zur_vorigen")]
    [TestCase(Fragen, "wartet", Fragen, TestName = "M2_Menue_bleibt_offen_Fokus_bleibt_wenn_eine_andere_Wahl_gesetzt_wird")]
    public async Task M2_Wenn_das_Menue_offen_ist_und_ein_anderer_die_fokussierte_Wahl_setzt_dann_bleibt_es_offen_und_der_Fokus_steht_sichtbar_auf_der_naechsten_Wahl(
        string fokussiert, string gesetzt, string erwartet)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await signale.OeffneMenueMitTastaturAsync();
        await signale.GeheMitPfeilZuOptionAsync(fokussiert);

        await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, gesetzt);

        await signale.MenueIstOffenAsync();
        await signale.ZeigtAngebotAsync(new[] { Fragen, Wartet }.Where(name => name != (gesetzt == "fragen" ? Fragen : Wartet)).ToArray());
        await signale.FokusAufOptionSichtbarAsync(erwartet);
        Assert.That(signale.SchreibendeAnfragen(), Is.Empty);
    }

    [Test]
    public async Task M2_Wenn_ein_anderer_das_letzte_angebotene_Signal_setzt_dann_schliesst_das_Menue_und_der_Fokus_steht_am_Einstieg()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "wartet");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await signale.OeffneMenueMitTastaturAsync();

        await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, "fragen");

        await signale.MenueIstZuAsync();
        await signale.FokusAufEinstiegAsync();
    }

    // Nacharbeit 2 (Entwicklertest #110): der Einstieg, der den Fokus nach dem Schließen übernimmt, liegt im sichtbaren Ausschnitt des scrollenden
    // Fensterbereichs — auch wenn dieser vorher oben stand (vorher: Fokus auf einem abgeschnittenen Einstieg, je nach Inhaltshöhe und Scrollstand).
    [TestCase(1280, 900)]
    [TestCase(320, 480)]
    public async Task M2_Wenn_ein_anderer_das_letzte_angebotene_Signal_setzt_und_der_Fensterbereich_oben_steht_dann_ist_der_Fokus_am_Einstieg_sichtbar_und_unverdeckt(int breite, int hoehe)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "wartet");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await seite.Aufgabenfenster.SetzeBreiteAsync(breite, hoehe);
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await signale.OeffneMenueMitTastaturAsync();
        await signale.ScrolleDenFensterbereichNachObenAsync();

        await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, "fragen");

        await signale.MenueIstZuAsync();
        await signale.FokusAufEinstiegAsync();
    }

    // Nacharbeit 2, Ursache der Suite-Rotläufe: Die Herkunft zeichnet nach derselben Meldung später und schiebt den schon fokussierten Einstieg aus dem Ausschnitt.
    [TestCase(1280, 900)]
    [TestCase(320, 480)]
    public async Task M2_Wenn_nach_dem_Fokus_am_Einstieg_Inhalt_darueber_nachwaechst_dann_bleibt_der_Fokus_sichtbar_und_unverdeckt(int breite, int hoehe)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "wartet");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await seite.Aufgabenfenster.SetzeBreiteAsync(breite, hoehe);
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await signale.OeffneMenueMitTastaturAsync();
        await signale.ScrolleDenFensterbereichNachObenAsync();
        await signale.LasseNachDemNaechstenFokusAmEinstiegInhaltDarueberWachsenAsync();

        await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, "fragen");

        await signale.MenueIstZuAsync();
        await signale.FokusAufEinstiegAsync();
    }

    [Test]
    public async Task M2_Wenn_der_Fokus_ausserhalb_des_Menues_landet_dann_schliesst_es_weiterhin()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.OeffneMenueMitTastaturAsync();

        await signale.FokussiereDasSchliessenAsync();

        await signale.MenueIstZuAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(signale.SchreibendeAnfragen(), Is.Empty);
    }

    [Test]
    public async Task M2_Wenn_neben_das_offene_Menue_geklickt_wird_ohne_dass_der_Fokus_wechselt_dann_schliesst_es_und_sendet_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.DruckAufDieUeberschriftBehaeltDenFokusAsync();
        await signale.OeffneMenueMitTastaturAsync();

        await signale.KlickeDanebenAsync();

        await signale.MenueIstZuAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(signale.SchreibendeAnfragen(), Is.Empty);
    }

    [Test]
    public async Task M3_Wenn_der_Superadmin_nach_dem_Laden_des_Boards_ein_Signal_einrichtet_und_mi_es_waehlt_dann_zeigt_die_Karte_Bezeichnung_und_Farbe_ohne_Neuladen()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Brett, "board");
        var signale = seite.Aufgabensignale;
        await signale.KarteOhneZeichenAsync("Login reparieren");
        await fall.GegebenDasSignalAsync("ressourcen", Neu, "blue");

        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await seite.Aufgabenfenster.IstOffenAsync();
        await signale.OeffneMenueMitTastaturAsync();
        Assert.That(await signale.AngeboteneAsync(), Does.Contain(Neu));
        await signale.WaehleMitTastaturAsync(Neu);
        await signale.ZeigtAsync(Neu);
        await seite.Aufgabenfenster.KlickeSchliessenAsync();

        await signale.KarteTraegtAsync("Login reparieren", $"Signal: {Neu}", Neu, farbig: true);
        await signale.KarteHatPalettenfarbeAsync("Login reparieren", "blue");
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/signale/ressourcen" }), "ohne Neuladen");
    }

    public enum Reihenfolge
    {
        ErstSignalDannBeschreibung,
        ErstBeschreibungDannSignal
    }

    [TestCase(Reihenfolge.ErstSignalDannBeschreibung)]
    [TestCase(Reihenfolge.ErstBeschreibungDannSignal)]
    public async Task M4_Wenn_mi_einen_Beschreibungsentwurf_offen_hat_und_ein_anderer_nur_ein_Signal_setzt_dann_meldet_das_Fenster_die_Aufgabe_und_erst_eine_geaenderte_Beschreibung_die_Beschreibung(
        Reihenfolge reihenfolge)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        var beschreibung = seite.Beschreibung;
        await beschreibung.WarteBisDerStromOffenIstAsync();
        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Entwurf ✓ bleibt");

        if (reihenfolge == Reihenfolge.ErstSignalDannBeschreibung)
        {
            await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, "wartet");
            await signale.ZeigtAsync(Wartet);
            await beschreibung.ZeigtStatusAsync(Geaendert);
            await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Neu von sa");
            await beschreibung.ZeigtStatusAsync(BeschreibungGeaendert);
        }
        else
        {
            await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Neu von sa");
            await beschreibung.ZeigtStatusAsync(BeschreibungGeaendert);
            await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, "wartet");
            await signale.ZeigtAsync(Wartet);
            await beschreibung.ZeigtStatusAsync(BeschreibungGeaendert);
        }

        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Entwurf ✓ bleibt"), "der Entwurf bleibt Zeichen für Zeichen");
    }

    [Test]
    public async Task S_a_Wenn_ein_Signalname_in_Rechts_nach_links_Schrift_beginnt_dann_steht_jeder_Name_auf_der_Karte_in_einem_eigenen_bdi_und_die_Nachbarn_bleiben_lesbar()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasSignalAsync("arr", Umgekehrt, "red");
        await fall.GegebenDasSignalAsync("danach", "Danach folgt der Nachbar", "blue");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "arr");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "danach");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Brett, "board");

        var namen = await seite.Aufgabensignale.NamenIsoliertAsync("Login reparieren", Umgekehrt, "Danach folgt der Nachbar");

        Assert.That(namen, Does.Contain("Danach folgt der Nachbar|isolate:ltr"), "der Nachbar liest sich von links nach rechts");
        Assert.That(namen.All(name => name.Contains("|isolate:")), Is.True, "jedes bdi isoliert");
    }

    [Test]
    public async Task S_a_Wenn_mi_ein_Signal_mit_Rechts_nach_links_Schrift_im_Namen_setzt_dann_steht_die_Bezeichnung_in_der_Statusmeldung_in_einem_eigenen_bdi()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasSignalAsync("arr", Umgekehrt, "red");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;

        await signale.OeffneMenueMitTastaturAsync();
        await signale.WaehleMitTastaturAsync(Umgekehrt);

        await signale.StatusAsync($"Signal „{Umgekehrt}“ gesetzt.");
        await signale.StatusNenntIsoliertAsync(Umgekehrt);
        await signale.NimmMitTastaturZurueckAsync(Umgekehrt);
        await signale.StatusAsync($"Signal „{Umgekehrt}“ zurückgenommen.");
        await signale.StatusNenntIsoliertAsync(Umgekehrt);
    }

    [TestCase(false, TestName = "S_b_Mausauswahl_im_Menue_mit_Klickfokus")]
    [TestCase(true, TestName = "S_b_Mausauswahl_im_Menue_in_einem_Browser_ohne_Klickfokus")]
    public async Task S_b_Wenn_mi_eine_Option_des_Menues_mit_der_Maus_waehlt_dann_geht_genau_ein_PUT_hinaus_auch_wenn_der_Druck_den_Fokus_nur_entzieht(bool ohneKlickfokus)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        if (ohneKlickfokus)
        {
            await signale.OhneKlickfokusAsync();
        }

        await signale.KlickeEinstiegAsync();
        await signale.MenueIstOffenAsync();
        await signale.KlickeOptionAsync(Wartet);

        await signale.ZeigtAsync(Wartet);
        await signale.StatusAsync($"Signal „{Wartet}“ gesetzt.");
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/signale/wartet" }));
    }

    // Nacharbeit 3: Eine späte Antwort eines anderen Abschnitts (die Herkunft) schob das Menü zwischen Drücken und Loslassen weg; der Klick fiel
    // ins Leere, es ging kein PUT hinaus. Die Wahl gilt der Option, auf die der Druck traf.
    [TestCase(false, TestName = "S_d_Mausklick_waehrend_das_Menue_nachrutscht_mit_Klickfokus")]
    [TestCase(true, TestName = "S_d_Mausklick_waehrend_das_Menue_nachrutscht_in_einem_Browser_ohne_Klickfokus")]
    public async Task S_d_Wenn_waehrend_des_Mausklicks_auf_eine_Option_Inhalt_darueber_nachwaechst_dann_geht_genau_ein_PUT_fuer_diese_Option_hinaus(bool ohneKlickfokus)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        if (ohneKlickfokus)
        {
            await signale.OhneKlickfokusAsync();
        }

        await signale.KlickeEinstiegAsync();
        await signale.MenueIstOffenAsync();
        await signale.LasseBeimDruckAufEineOptionInhaltDarueberWachsenAsync();
        await signale.KlickeOptionAsync(Wartet);

        Assert.That(await signale.InhaltIstGewachsenAsync(), Is.True, "die Probe hat das Menü wirklich verschoben");
        await signale.ZeigtAsync(Wartet);
        await signale.StatusAsync($"Signal „{Wartet}“ gesetzt.");
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/signale/wartet" }));
    }

    [TestCase(403, "zugriff.verweigert", "Du darfst die Signale dieser Aufgabe nicht mehr ändern.", TestName = "S_c_403_nennt_im_Fenster_den_Wortlaut")]
    [TestCase(404, "aufgabe.nicht-gefunden", "Die Aufgabe ist nicht mehr verfügbar.", TestName = "S_c_404_nennt_im_Fenster_den_Wortlaut")]
    [TestCase(400, "signal.zu-viele", "Höchstens 50 Signale an einer Aufgabe. Nimm zuerst eines zurück.", TestName = "S_c_zu_viele_Signale_nennt_im_Fenster_den_Wortlaut")]
    public async Task S_c_Wenn_der_Server_das_Setzen_mit_einem_Fehler_abweist_dann_zeigt_das_Fenster_den_Wortlaut_mit_Zuordnung(int status, string fehler, string meldung)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.ZeigtLeerzustandAsync();
        await signale.BeantworteAsync("PUT", status, null, fehler);

        await signale.OeffneMenueMitTastaturAsync();
        await signale.WaehleMitTastaturAsync(Fragen);

        await signale.MeldungAsync(meldung);
        await signale.MenueIstZuAsync();
    }
}
