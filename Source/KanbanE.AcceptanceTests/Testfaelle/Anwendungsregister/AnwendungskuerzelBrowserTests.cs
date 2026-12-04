using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelBrowserTests
{
    [Test]
    public async Task R4_Wenn_Anwendungen_Personen_und_Benutzer_den_Dialog_oeffnen_dann_sendet_jede_Ansicht_nur_an_ihren_Weg()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.LegeGleichlautendenBenutzerAnAsync("kx", "Person zum Kürzel");
        var anwendung = KanbanD with { Kuerzel = "kx" };
        await register.TrageEinAsync(anwendung);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Kuerzel.PruefeWechselwegDerAnwendungAsync(anwendung.Name, "kx", "ka");
        await browser.Personen.OeffneUeberKontomenueAsync();
        await browser.Kuerzel.PruefeWechselwegDerPersonAsync("Person zum Kürzel", "kx", "kb");
        await browser.Benutzer.OeffneUeberKontoUndNavigationAsync();
        await browser.Kuerzel.PruefeWechselwegDesBenutzersAsync("kb", "kc");

        await register.ErwarteRegisterAsync(anwendung with { Kuerzel = "ka" });
    }

    [TestCase("Name mit <em>Daten</em>")]
    [TestCase("יישום")]
    [TestCase("""<img src=x onerror="window.__x=1">""")]
    public async Task O2_Wenn_ein_Name_Fremdtext_enthaelt_dann_bleibt_er_im_Dialog_und_im_Erfolg_ein_isolierter_Text(string name)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        var anwendung = KanbanD with { Name = name };
        await register.TrageEinAsync(anwendung);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.PruefeFremdtextBeimKuerzelwechselAsync(anwendung, "kx");

        Assert.That(await browser.Anwendungen.SkriptLiefAsync(), Is.False, "O2: der Name läuft nie als Markup");
        await register.ErwarteRegisterAsync(anwendung with { Kuerzel = "kx" });
    }

    [Test]
    public async Task N7_Wenn_sich_die_Eingabe_nach_Bestaetigung_aendert_dann_gilt_die_Bestaetigung_nicht_mehr()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.WechsleErstNachNeuerBestaetigungAsync(KanbanD, "kx", "ky");

        await register.ErwarteRegisterAsync(KanbanD with { Kuerzel = "ky" });
    }

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    [TestCase(false, 320)]
    public async Task Wenn_die_Folgen_angezeigt_werden_dann_schreibt_nur_Bestaetigen_und_der_Fokus_folgt_dem_Kuerzel(bool dunkel, int breite)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        await using var browser = await register.MeldeImBrowserAnAsync(dunkel, breite);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.ErwarteKuerzelaktionenAsync(KanbanD, Gitreview);
        await browser.Anwendungen.PruefeFolgenUndBrichAbAsync(KanbanD, "kx");
        await register.ErwarteRegisterAsync(Gitreview, KanbanD);
        await browser.Anwendungen.BestaetigeKuerzelwechselAsync(KanbanD, "kx");

        await register.ErwarteRegisterAsync(Gitreview, KanbanD with { Kuerzel = "kx" });
    }

    [Test]
    public async Task O3_Wenn_der_Dialog_in_jedem_Zustand_auf_jedem_Weg_geschlossen_wird_dann_wird_nie_gesendet()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        var kuerzelwege = browser.Anwendungen.BeobachteKuerzelwege();

        foreach (var zustand in Enum.GetValues<Dialogzustand>())
        {
            foreach (var weg in Enum.GetValues<Schliessweg>())
            {
                await browser.Anwendungen.SchliesseDialogOhneZuSendenAsync(KanbanD, "kx", zustand, weg);
                Assert.That(kuerzelwege().Where(anfrage => anfrage.StartsWith("PUT", StringComparison.Ordinal)), Is.Empty, $"{zustand} / {weg}");
            }
        }

        Assert.That(kuerzelwege(), Is.Not.Empty, "Positivkontrolle: die Folgen wurden in den Fällen geprüft (GET)");
        await register.ErwarteRegisterAsync(KanbanD);
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(0);
    }

    [Test]
    public async Task O1_Wenn_Kuerzel_einen_Pfad_umbauen_wuerden_dann_gehen_beide_Anfragen_nur_an_das_kodierte_Segment_dieser_Zeile()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        var zeilen = new[]
        {
            new Anwendungszeile("../personen/kx", "Pfadprobe eins", null), new Anwendungszeile("a?b", "Pfadprobe zwei", null),
            new Anwendungszeile("%2e%2e", "Pfadprobe drei", null)
        };
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.FaelscheDieListeUndDieKuerzelwegeAsync(zeilen);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        var kuerzelwege = browser.Anwendungen.BeobachteKuerzelwege();

        foreach (var zeile in zeilen)
        {
            await browser.Anwendungen.WechsleOhneAntwortAnDenServerAsync(zeile, "ky");
        }

        var erwartet = zeilen.SelectMany(zeile => new[]
        {
            $"GET /api/anwendungen/{Uri.EscapeDataString(zeile.Kuerzel)}/kuerzel-folgen?neu=ky",
            $"PUT /api/anwendungen/{Uri.EscapeDataString(zeile.Kuerzel)}/kuerzel"
        });
        Assert.That(kuerzelwege(), Is.EqualTo(erwartet), "O1: je Zeile genau eine Folgen- und eine Wechselanfrage, nie an einen anderen Pfad");
        await register.ErwarteRegisterAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A9_Wenn_kein_Superadmin_die_Anwendungen_oeffnet_dann_gibt_es_keine_Kuerzelaktion_und_keine_Anfrage(bool alsJb)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync(KanbanD.Kuerzel, KanbanD.Name);
        await fall.GegebenDieAnwendungAsync(Gitreview.Kuerzel, Gitreview.Name);
        Anmeldeseite seite;
        if (alsJb)
        {
            seite = await fall.GegebenJbImBrowserAsync();
        }
        else
        {
            seite = await fall.GegebenMiImBrowserAsync();
        }

        await using var browser = seite;
        var kuerzelwege = browser.Anwendungen.BeobachteKuerzelwege();
        await browser.Anwendungen.OeffneUeberAdresseAsync();

        await browser.Anwendungen.ErwarteLesbareZeilenOhneKuerzelaktionAsync(new Anwendungszeile(KanbanD.Kuerzel, KanbanD.Name, null),
            new Anwendungszeile(Gitreview.Kuerzel, Gitreview.Name, null));
        Assert.That(kuerzelwege(), Is.Empty, "A9: keine Anfrage an …/kuerzel*");
    }

    [Test]
    public async Task K2_K6_Wenn_Folgen_vorliegen_dann_nennt_die_Warnung_die_Zahlen_und_die_Hinweise_am_Kuerzel_sagen_nicht_mehr_fest()
    {
        await using var fall = await AufgabeLesen.GegebenDieMatrixweltAsync();
        await using var browser = await fall.GegebenDerSuperadminInDenAnwendungenAsync();
        var kd = new Anwendungszeile("kd", "kanbanD", "ssh://host/kanbanD");

        await browser.Anwendungen.PruefeWarnungMitZahlenAsync(kd, "kx", "Folgt ohne Zutun: Herkunft an 3 Aufgaben, Name und Repository-Text.",
            "Bleibt als Text stehen: „kd:“ in 3 Aufgaben und 1 Info-Bereich.");
        await browser.Anwendungen.PruefeWarnungMitZahlenAsync(new Anwendungszeile("gw", "gitreviewA", null), "gx", "Keine Herkunft an Aufgaben.",
            "Keine Erwähnungen von gw: gefunden.");
        await browser.Anwendungen.ErwarteHinweiseAmKuerzelAsync(kd);
    }

    [Test]
    public async Task B0779_Wenn_das_neue_Kuerzel_abgewiesen_wird_dann_steht_die_Meldung_in_Worten_am_Feld_und_die_Eingabe_bleibt()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        await register.WechsleKuerzelAsync(KanbanD, "kx");
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        const string vergeben = "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.";

        await browser.Anwendungen.PruefeFeldmeldungAsync(Gitreview, "KX", "Das Kürzel braucht 1 bis 8 Kleinbuchstaben oder Ziffern (a–z, 0–9).");
        await browser.Anwendungen.PruefeFeldmeldungAsync(Gitreview, "kd", vergeben);
        await browser.Anwendungen.PruefeFeldmeldungAsync(Gitreview, "kx", vergeben);
        await browser.Anwendungen.PruefeFeldmeldungAsync(Gitreview, "gw", "Das neue Kürzel ist mit dem bisherigen identisch.");

        await register.ErwarteRegisterAsync(Gitreview, KanbanD with { Kuerzel = "kx" });
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(1);
    }

    [Test]
    public async Task B0779_Wenn_die_Anwendung_hinter_dem_offenen_Dialog_ein_neues_Kuerzel_bekam_dann_meldet_der_Dialog_es_und_sendet_nichts()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.PruefeVeralteteAnwendungImDialogAsync(KanbanD,
            () => register.WechsleKuerzelAsync(KanbanD, "kx"), KanbanD with { Kuerzel = "kx" });

        await register.ErwarteRegisterAsync(KanbanD with { Kuerzel = "kx" });
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(1);
    }

    [Test]
    public async Task CR_M1_Wenn_das_Kuerzel_nach_der_Warnung_einer_anderen_Anwendung_gehoert_dann_meldet_der_Dialog_es_und_nichts_wird_umbenannt()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        var andere = new Anwendungszeile("kd", "Andere Anwendung", null);

        await browser.Anwendungen.PruefeAusgetauschteAnwendungNachWarnungAsync(KanbanD, "kx", async () =>
        {
            await register.EntferneAsync("kd");
            await register.TrageEinAsync(andere);
        }, andere);

        await register.ErwarteRegisterAsync(Gitreview, andere);
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(0);
    }

    [Test]
    public async Task G32_Wenn_der_Server_den_Code_der_Personen_meldet_dann_zeigt_der_Dialog_der_Anwendungen_die_allgemeine_Abweisung()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.PruefeAllgemeineAbweisungBeiCodeDerPersonenAsync(KanbanD, "kx");

        await register.ErwarteRegisterAsync(KanbanD);
    }

    [TestCase(Neuladezustand.Unbekannt)]
    [TestCase(Neuladezustand.Netzabbruch)]
    public async Task UX_M1_Wenn_der_Dialog_nur_noch_Liste_neu_laden_anbietet_dann_sendet_Enter_im_Feld_nichts(Neuladezustand zustand)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.PruefeEnterImNeuladezustandAsync(KanbanD, zustand, () => register.WechsleKuerzelAsync(KanbanD, "kx"));
    }

    [TestCase(600)]
    [TestCase(640)]
    [TestCase(660)]
    [TestCase(720)]
    [TestCase(768)]
    public async Task UX_M2_Wenn_die_Liste_eng_ist_dann_bleiben_Namen_lesbar_und_alle_drei_Aktionen_erreichbar(int breite)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        await using var browser = await register.MeldeImBrowserAnAsync(false, breite);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.ErwarteLesbareZeilenMitErreichbarenAktionenAsync(KanbanD, Gitreview);
    }
}
