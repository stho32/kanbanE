using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class SpaltenmenueImBrowserTests
{
    [Test]
    public async Task Wenn_Tom_eine_Karte_ueber_das_Menue_anlegt_dann_steht_sie_oben_in_In_Arbeit()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await fall.GegebenKarteInArbeitAsync("Vorhandene Karte");
        await using var seite = await fall.WennOeffnetAsync("tk");
        var dialog = seite.Aufgabendialog;

        await seite.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await seite.Spaltenmenue.WaehleKarteHinzufuegenAsync();
        await dialog.IstOffenMitFokusImTitelAsync();
        await dialog.NenntOrtAsync("Entwicklung · In Arbeit");
        await dialog.WennMiAnlegtAsync("Login prüfen");

        await seite.Boardsicht.ZeigtKartenAsync(1, "Login prüfen", "Vorhandene Karte");
        await seite.NeuLadenAsync();
        await seite.Boardsicht.ZeigtKartenAsync(1, "Login prüfen", "Vorhandene Karte");
    }

    [Test]
    public async Task Wenn_Tom_das_Menue_oeffnet_und_abbricht_dann_bleiben_Spalte_und_Fokus_erhalten([Values] Menueausloeser ausloeser)
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync("tk");
        var dialog = seite.Aufgabendialog;
        var menue = seite.Spaltenmenue;
        await menue.IstGeschlossenAsync();
        await dialog.ZaehleAnlegeanfragenAsync();

        await menue.OeffneAsync("In Arbeit", ausloeser);
        await menue.ZeigtNurKarteHinzufuegenAsync("In Arbeit");
        await menue.WaehleKarteHinzufuegenAsync();
        await dialog.IstOffenMitFokusImTitelAsync();
        await dialog.NenntOrtAsync("Entwicklung · In Arbeit");
        await dialog.BrichAbAsync();

        await menue.KnopfIstFokussiertAsync("In Arbeit");
        await seite.Boardsicht.ZeigtKartenAsync(1);
        Assert.That(dialog.Anlegeanfragen, Is.Zero);
    }

    [TestCase("Enter")]
    [TestCase("Space")]
    [TestCase("ArrowDown")]
    [TestCase("ArrowUp")]
    public async Task Wenn_Tom_die_Tastatur_am_Knopf_nutzt_dann_oeffnet_das_Menue_und_Escape_fuehrt_zurueck(string taste)
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync("tk");
        var menue = seite.Spaltenmenue;

        await menue.DrueckeAmKnopfAsync("In Arbeit", taste);
        await menue.ZeigtNurKarteHinzufuegenAsync("In Arbeit");
        await menue.DrueckeAsync("Escape");

        await menue.IstGeschlossenAsync();
        await menue.KnopfIstFokussiertAsync("In Arbeit");
    }

    [Test]
    public async Task Wenn_Tom_die_Spalte_wechselt_dann_schliesst_das_erste_Menue()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync("tk");
        var menue = seite.Spaltenmenue;
        await menue.OeffneAsync("Zu erledigen", Menueausloeser.Knopf);
        await menue.ZeigtNurKarteHinzufuegenAsync("Zu erledigen");

        await menue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);

        await menue.ZeigtNurKarteHinzufuegenAsync("In Arbeit");
        await menue.KnopfIstEingeklapptAsync("Zu erledigen");
    }

    [Test]
    public async Task Wenn_Jonas_eingeladen_ist_dann_bleibt_nur_der_Spaltenlageschalter_neben_Name_und_Zahl()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var jonas = await fall.WennOeffnetAsync("jb");
        await using var tom = await fall.WennOeffnetAsync("tk");
        var menue = jonas.Spaltenmenue;

        await tom.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Rechtsklick);
        await tom.Spaltenmenue.ZeigtNurKarteHinzufuegenAsync("In Arbeit");
        await menue.KoepfeHabenNurSpaltenlageschalterAsync();
        await jonas.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await menue.KontextwegeOeffnenNichtsAsync("In Arbeit");
    }

    [TestCase("mi")]
    [TestCase("sa")]
    public async Task Wenn_eine_Administratorin_das_Menue_oeffnet_dann_hat_es_alle_vier_Eintraege(string person)
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync(person);

        await seite.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);

        await seite.Spaltenmenue.ZeigtAdministratoreintraegeAsync();
    }

    [TestCase("mi", false, "entwicklung", "Entwicklung")]
    [TestCase("mi", true, "qa-team", "QA-Team")]
    [TestCase("sa", false, "entwicklung", "Entwicklung")]
    [TestCase("sa", true, "entwicklung", "Entwicklung")]
    public async Task Wenn_Spalten_einrichten_gewaehlt_wird_dann_folgen_Adresse_Fokus_und_Rueckweg(string person, bool perTastatur, string slug, string titel)
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        var richtetQaTeamEin = slug == "qa-team";
        if (richtetQaTeamEin)
        {
            await fall.GegebenQaTeamAsync();
        }

        await using var seite = await fall.WennOeffnetAsync(person, slug: slug, titel: titel);
        await seite.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);

        await seite.Spaltenmenue.WaehleSpaltenEinrichtenAsync(perTastatur, slug);

        await seite.Boardsicht.ZeigtTitelAsync(titel);
    }

    [Test]
    public async Task Wenn_Mira_nach_links_ordnet_dann_liest_Tom_live_nach_und_beide_behalten_den_Fokus()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var mira = await fall.WennOeffnetAsync("mi");
        await using var tom = await fall.WennOeffnetAsync("tk");
        await mira.Beschreibung.WarteBisDerStromOffenIstAsync();
        await tom.Beschreibung.WarteBisDerStromOffenIstAsync();
        await tom.Spaltenmenue.DrueckeAmKnopfAsync("Erledigt", "Escape");
        await mira.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);

        await mira.Spaltenmenue.OrdneNachLinksAsync(perTastatur: true);

        await mira.Boardsicht.ZeigtSpaltenAsync(("In Arbeit", "0"), ("Zu erledigen", "0"), ("Erledigt", "0"));
        await tom.Boardsicht.ZeigtSpaltenAsync(("In Arbeit", "0"), ("Zu erledigen", "0"), ("Erledigt", "0"));
        await mira.Spaltenmenue.KnopfIstFokussiertAsync("In Arbeit");
        await tom.Spaltenmenue.KnopfIstFokussiertAsync("Erledigt");
        await mira.Spaltenmenue.SagtAnAsync("In Arbeit an Stelle 1 von 3");
        await mira.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await mira.Spaltenmenue.VersucheGesperrtenZugAsync("links", "Schon die erste Spalte");
        Assert.That(mira.Ordnungsanfragen, Is.EqualTo(1));
    }

    [TestCase("Zu erledigen", "links", "Schon die erste Spalte")]
    [TestCase("Erledigt", "rechts", "Schon die letzte Spalte")]
    public async Task Wenn_Enter_am_Rand_gedrueckt_wird_dann_sendet_nur_der_moegliche_Zug(string spalte, string richtung, string grund)
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var mira = await fall.WennOeffnetAsync("mi");
        var menue = mira.Spaltenmenue;
        await menue.OeffneAsync(spalte, Menueausloeser.Knopf);

        await menue.VersucheGesperrtenZugAsync(richtung, grund);
        await mira.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        Assert.That(mira.Ordnungsanfragen, Is.Zero);
        var sperrtLinkenRand = richtung == "links";
        if (sperrtLinkenRand)
        {
            await menue.OrdneNachRechtsAsync();
            await menue.SagtAnAsync("Zu erledigen an Stelle 2 von 3");
        }
        else
        {
            await menue.OrdneNachLinksAsync();
            await menue.SagtAnAsync("Erledigt an Stelle 2 von 3. Abschlussspalte ist jetzt „In Arbeit“.");
        }
        Assert.That(mira.Ordnungsanfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_nur_eine_Spalte_bleibt_dann_sind_beide_Richtungen_mit_eigenem_Grund_gesperrt()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await fall.WennEinZweiterAdministratorEineSpalteEntferntAsync("Zu erledigen");
        await fall.WennEinZweiterAdministratorEineSpalteEntferntAsync("Erledigt");
        await using var mira = await fall.WennOeffnetAsync("mi");
        await mira.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);

        await mira.Spaltenmenue.VersucheGesperrtenZugAsync("links", "Schon die erste Spalte");
        await mira.Spaltenmenue.VersucheGesperrtenZugAsync("rechts", "Schon die letzte Spalte");

        await mira.Boardsicht.ZeigtSpaltenAsync(("In Arbeit", "0"));
        Assert.That(mira.Ordnungsanfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Abschluss_wechselt_dann_bleibt_der_Hinweis_bis_zur_naechsten_Ansage()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var mira = await fall.WennOeffnetAsync("mi");
        await mira.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mira.Spaltenmenue.OeffneAsync("Erledigt", Menueausloeser.Knopf);

        await mira.Spaltenmenue.OrdneNachLinksAsync();
        await mira.Spaltenmenue.ZeigtAbschlusshinweisAsync("Abschlussspalte ist jetzt „In Arbeit“.");
        await mira.Spaltenmenue.OeffneAsync("Zu erledigen", Menueausloeser.Knopf);
        await mira.Spaltenmenue.ZeigtAbschlusshinweisAsync("Abschlussspalte ist jetzt „In Arbeit“.");
        await fall.WennEinZweiterAdministratorOrdnetAsync("Zu erledigen", 1);

        await mira.Spaltenmenue.SagtAnAsync("Die Spalten wurden geändert.");
        await mira.Boardsicht.ZeigtSpaltenAsync(("Erledigt", "0"), ("Zu erledigen", "0"), ("In Arbeit", "0"));
        await mira.Spaltenmenue.KnopfIstFokussiertAsync("Zu erledigen");
    }

    [Test]
    public async Task Wenn_das_Recht_waehrend_des_offenen_Menues_gesenkt_wird_dann_liest_die_Sicht_das_Recht_neu()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var mira = await fall.WennOeffnetAsync("mi", ohneWeckrufe: true);
        await mira.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await fall.WennEinZweiterAdministratorMiraAufBearbeitenSetztAsync();

        await mira.Spaltenmenue.OrdneNachLinksAsync();

        await mira.Spaltenmenue.MeldetFehlerAsync("Du darfst die Spalten dieses Boards nicht ordnen.");
        await mira.Spaltenmenue.KnopfIstFokussiertAsync("In Arbeit");
        await mira.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await mira.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await mira.Spaltenmenue.ZeigtNurKarteHinzufuegenAsync("In Arbeit");
        Assert.That(mira.Ordnungsanfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_gewaehlte_Spalte_inzwischen_entfernt_wurde_dann_liest_die_Sicht_nach_und_fokussiert_den_Boardtitel()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var mira = await fall.WennOeffnetAsync("mi", ohneWeckrufe: true);
        await mira.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await fall.WennEinZweiterAdministratorEineSpalteEntferntAsync("In Arbeit");

        await mira.Spaltenmenue.OrdneNachLinksAsync();

        await mira.Spaltenmenue.MeldetFehlerAsync("Die Spalte gibt es nicht mehr. Die Sicht wurde aktualisiert.");
        await mira.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("Erledigt", "0"));
        await mira.Spaltenmenue.BoardtitelIstFokussiertAsync("Entwicklung");
        Assert.That(mira.Ordnungsanfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_das_Ordnen_einen_Konflikt_meldet_dann_liest_die_Sicht_nach_ohne_neu_zu_senden()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var mira = await fall.WennOeffnetAsync("mi", ohneWeckrufe: true);
        await mira.Spaltenmenue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await mira.Spaltenmenue.SperreSchreibenMitKonfliktAsync();
        await fall.WennEinZweiterAdministratorOrdnetAsync("Erledigt", 0);

        await mira.Spaltenmenue.OrdneNachLinksAsync();

        await mira.Spaltenmenue.MeldetFehlerAsync("Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Sicht wird neu gelesen.");
        await mira.Boardsicht.ZeigtSpaltenAsync(("Erledigt", "0"), ("Zu erledigen", "0"), ("In Arbeit", "0"));
        await mira.Spaltenmenue.KnopfIstFokussiertAsync("In Arbeit");
        Assert.That(mira.Ordnungsanfragen, Is.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_das_Administratormenue_bei_360_Pixeln_oeffnet_dann_passt_es_an_jeder_Spalte_ins_Fenster(bool dunkel)
    {
        const int breite = 360;
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var mira = await fall.WennOeffnetAsync("mi", breite, dunkel);
        foreach (var spalte in new[] { "Zu erledigen", "In Arbeit", "Erledigt" })
        {
            await mira.Spaltenmenue.OeffneAsync(spalte, Menueausloeser.Knopf);
            await mira.Spaltenmenue.ZeigtAdministratoreintraegeAsync();
            await mira.Spaltenmenue.PasstInsFensterAsync(spalte, breite);
            await mira.Spaltenmenue.DrueckeAsync("Escape");
        }
    }

    [Test]
    public async Task Wenn_Tom_nur_noch_eingeladen_ist_dann_verschwindet_das_offene_Menue_mit_seinem_Knopf()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync("tk");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        var menue = seite.Spaltenmenue;
        await menue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await menue.ZeigtNurKarteHinzufuegenAsync("In Arbeit");

        await fall.WennMiraTomNurNochEinlaedtAsync();

        await menue.IstGeschlossenAsync();
        await menue.KoepfeHabenNurSpaltenlageschalterAsync();
        await menue.SpaltenkopfIstFokussiertAsync("In Arbeit");
    }

    [Test]
    public async Task Wenn_In_Arbeit_neu_gezeichnet_wird_dann_folgt_der_Fokus_dem_neuen_Menueknopf()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync("tk");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        var menue = seite.Spaltenmenue;
        await menue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await menue.ZeigtNurKarteHinzufuegenAsync("In Arbeit");

        await fall.GegebenKarteInArbeitAsync("Neue Karte von Mira");

        await seite.Boardsicht.ZeigtKartenAsync(1, "Neue Karte von Mira");
        await menue.IstGeschlossenAsync();
        await menue.KnopfIstFokussiertAsync("In Arbeit");
    }

    [Test]
    public async Task Wenn_In_Arbeit_waehrend_des_Dialogs_neu_gezeichnet_wird_dann_fuehrt_Abbrechen_zum_neuen_Menueknopf()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync("tk");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        var menue = seite.Spaltenmenue;
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await menue.OeffneAsync("In Arbeit", Menueausloeser.Knopf);
        await menue.DrueckeAsync("Enter");
        await dialog.IstOffenMitFokusImTitelAsync();

        await fall.GegebenKarteInArbeitAsync("Neue Karte von Mira");
        await seite.Boardsicht.ZeigtKartenAsync(1, "Neue Karte von Mira");
        await dialog.BrichAbAsync();

        await menue.KnopfIstFokussiertAsync("In Arbeit");
        Assert.That(dialog.Anlegeanfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Spaltenkopf_ein_Touch_Kontextereignis_empfaengt_dann_oeffnet_nur_der_Knopf_das_Menue()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await using var seite = await fall.WennOeffnetAsync("tk", 360);
        var menue = seite.Spaltenmenue;

        await menue.SendeTouchKontextereignisAsync("Zu erledigen");
        await menue.IstGeschlossenAsync();
        await menue.TippeDenKnopfAsync("Zu erledigen");

        await menue.ZeigtNurKarteHinzufuegenAsync("Zu erledigen");
    }

    [TestCase(360, false)]
    [TestCase(360, true)]
    [TestCase(1280, false)]
    [TestCase(1280, true)]
    public async Task Wenn_jede_der_sechs_Spalten_geoeffnet_wird_dann_passt_das_Menue_und_sein_Ziel_ins_Fenster(int breite, bool dunkel)
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        var spalten = await fall.GegebenSechsSpaltenAsync();
        await using var seite = await fall.WennOeffnetAsync("tk", breite, dunkel);
        var menue = seite.Spaltenmenue;

        foreach (var spalte in spalten)
        {
            await menue.OeffneAsync(spalte, Menueausloeser.Knopf);
            await menue.ZeigtNurKarteHinzufuegenAsync(spalte);
            await menue.PasstInsFensterAsync(spalte, breite);
            await menue.DrueckeAsync("Escape");
            await menue.IstGeschlossenAsync();
        }
    }

    [Test]
    public async Task Wenn_der_Spaltenname_wie_Markup_aussieht_dann_bleibt_er_Text()
    {
        await using var fall = await Spaltenmenue.GegebenEntwicklungAsync();
        await fall.GegebenSpalteHeisstAsync("In Arbeit", "<b>x</b>");
        await using var seite = await fall.WennOeffnetAsync("tk");

        await seite.Spaltenmenue.OeffneAsync("<b>x</b>", Menueausloeser.Knopf);

        await seite.Spaltenmenue.ZeigtNurKarteHinzufuegenAsync("<b>x</b>");
        await seite.Spaltenmenue.KopfEnthaeltKeinFettElementAsync("<b>x</b>");
    }
}
