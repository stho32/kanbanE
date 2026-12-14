using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture, Category("Browser"), Category("Akzeptanz")]
public sealed class HauptnavigationTests
{
    [Test]
    public async Task Wenn_mi_im_Aufgabenfenster_abschaltet_dann_bleiben_Felder_und_Zustaendigkeit_unveraendert()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var neu = await welt.WennEinClientAnlegtAsync(await welt.MiAsync(), "Login reparieren", AufgabeAnlegen.Board, []);
        Assert.That(neu.Status, Is.EqualTo(201));
        await using var seite = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.PruefeAbschaltenImAufgabenfensterAsync();
    }

    [Test]
    public async Task Wenn_die_erste_Tastenwahl_spaet_scheitert_dann_bleibt_die_zweite_Wahl_wirksam()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.PruefeSchnelleTastenwahlAsync();
    }

    [Test]
    public async Task Wenn_mi_die_Tastenkuerzel_abschaltet_dann_gilt_das_in_einem_anderen_Browser_aber_nicht_fuer_jb()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        await using var a = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await a.PruefeUmschalterMitTasteAsync();
        await a.SchalteZeichenAusAsync();
        await a.PruefeAusAsync();
        await using var b = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await b.PruefeAusAsync();
        await using var c = await welt.GegebenJbImBrowserAufEntwicklungAsync();
        await c.PruefeUmschalterMitTasteAsync();
        await b.PruefeNeueAufgabeOhneZeichenAsync();
        await b.SchalteInHilfeEinAsync();
        await b.PruefeUmschalterMitTasteAsync();
    }

    [TestCase(360, "dunkel"), TestCase(360, "hell"), TestCase(1120, "dunkel"), TestCase(1120, "hell")]
    public async Task Wenn_die_Tastenwahl_scheitert_dann_bleiben_Fokus_Meldung_und_Wirkung(int breite, string thema)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.PruefeTastenfehlerAsync(breite, thema);
    }

    [Test]
    public async Task Wenn_sa_abschaltet_dann_verstummen_alle_registrierten_Zeichen_an_jedem_Ort()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenAufgabenAsync("Login reparieren");
        await using var seite = await welt.GegebenDerSuperadminImBrowserAufEntwicklungAsync();
        await seite.PruefeAlleZeichenAsync();
    }

    [Test]
    public async Task Wenn_die_Sitzung_fehlt_oder_das_Passwort_gewechselt_werden_muss_dann_bleiben_die_Kuerzel_gesperrt()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();
        await seite.OeffneAsync("/");
        await seite.WarteAufAnmeldeseiteAsync();
        await seite.PruefeGesperrteNavigationAsync();
        await seite.PruefeGesperrteHilfeAsync();
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/board/entwicklung");
        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);
        await seite.PruefeGesperrteNavigationAsync();
        await seite.PruefeGesperrteHilfeAsync();
    }

    [Test]
    public async Task Wenn_das_Aufgabenfenster_offen_ist_dann_bleiben_Seite_und_Fenster_stehen()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await welt.GegebenMiImBrowserAsync();
        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await seite.PruefeUnwirksameKuerzelAsync();
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
    }

    [TestCase("superadmin", true)]
    [TestCase("mi", true)]
    [TestCase("tk", false)]
    [TestCase("jb", false)]
    [TestCase("jk", false)]
    public async Task Wenn_die_Rolle_wechselt_dann_stimmen_Menue_Hilfe_und_alle_dreizehn_Kuerzel(string person, bool verwaltet)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("tk", "bearbeiten");
        await welt.GegebenHatAsync("jb", "eingeladen");
        await using var seite = await welt.MeldeImBrowserAnAsync(person);
        var kenntBoard = person != "jk";
        if (kenntBoard) await seite.ZeigeEntwicklungFuerNavigationAsync();

        await seite.PruefeSeitenkuerzelAsync(verwaltet, kenntBoard);
        if (kenntBoard) await seite.ZeigeEntwicklungFuerNavigationAsync();
        await seite.PruefeHauptmenueAsync(verwaltet, kenntBoard);
    }

    [TestCase("Menü")]
    [TestCase("Kürzel")]
    public async Task Wenn_das_Recht_nach_dem_Lesen_entfaellt_dann_sperrt_die_Einrichtung(string weg)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("ab", "administrator");
        await using var seite = await welt.MeldeImBrowserAnAsync("ab");
        await seite.ZeigeEntwicklungFuerNavigationAsync();
        await seite.BereiteEinrichtenVorAsync(weg);
        await welt.GegebenHatAsync("ab", "bearbeiten");
        await seite.PruefeGesperrtesEinrichtenAsync(weg);
    }

    [Test]
    public async Task Wenn_kein_Umschalter_sichtbar_ist_dann_tut_b_nichts_und_die_uebrigen_Kuerzel_wirken()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("superadmin");
        await seite.PruefeBOhneUmschalterAufInstanzseitenAsync(new[]
        {
            "#/instanz/signale", "#/instanz/ablage", "#/instanz/klassen", "#/instanz/anwendungen",
            "#/instanz/git-remotes", "#/instanz/transkripte", "#/instanz/nummernkreise"
        });
    }

    [TestCase("allgemein")]
    [TestCase("rechte")]
    [TestCase("spalten")]
    [TestCase("klassen")]
    [TestCase("anwendungen")]
    [TestCase("berichte")]
    [TestCase("termine")]
    [TestCase("transkripte")]
    public async Task Wenn_eine_Einrichtungsseite_neu_geladen_wird_dann_bleibt_Einrichten_in_Menue_und_Kuerzel(string einrichtungsseite)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi");
        await seite.PruefeEinrichtenNachNeuladenAsync(einrichtungsseite);
    }

    [TestCase(1120)]
    [TestCase(390)]
    public async Task Wenn_die_Rechteseite_besucht_wurde_dann_fuehrt_Board_im_Kopf_weiter_zur_Boardansicht(int breite)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", breite: breite);
        await seite.ZeigeEntwicklungFuerNavigationAsync();
        await seite.PruefeDassBoardImKopfNachDerRechteseiteWirktAsync(breite);
    }

    [Test]
    public async Task Wenn_ein_Nichtverwalter_die_Rechteseite_neu_laedt_dann_wird_Einrichten_nicht_angeboten()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("tk", "bearbeiten");
        await using var seite = await welt.MeldeImBrowserAnAsync("tk");
        await seite.PruefeKeinEinrichtenNachNeuladenDerRechteseiteAsync();
    }
    [TestCase("sa")]
    [TestCase("mi")]
    [TestCase("jb")]
    public async Task Wenn_die_Person_den_Ort_wechselt_dann_nennt_die_Hilfe_genau_die_wirksamen_Tasten(string person)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var antwort = await welt.WennEinClientAnlegtAsync(await welt.MiAsync(), "Login reparieren", AufgabeAnlegen.Board, []);
        Assert.That(antwort.Status, Is.EqualTo(201));
        await welt.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        await Aufgabenbestand.EntzieheAsync(welt.Testdatenbank, AufgabeAnlegen.Board, "mi");
        await Aufgabenbestand.GewaehreAsync(welt.Testdatenbank, AufgabeAnlegen.Board, "mi", 2);
        await using var seite = await (person switch
        {
            "sa" => welt.GegebenDerSuperadminImBrowserAufEntwicklungAsync(),
            "mi" => welt.GegebenMiImBrowserAufEntwicklungAsync(),
            "jb" => welt.GegebenJbImBrowserAufEntwicklungAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(person))
        });

        await seite.PruefeBoardhilfeAsync(person);
        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await seite.PruefeFensterhilfeAsync(person);
        await seite.PruefeHilfeAufBenutzerAsync(person == "sa");
    }

    [Test]
    public async Task Wenn_die_Hilfe_ueber_das_Konto_kommt_dann_kehrt_der_Fokus_dorthin_zurueck()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.PruefeHilfeImKontomenueAsync();
    }
    [Test]
    public async Task Wenn_die_Hilfe_Fremdtext_oder_einen_Defekt_trifft_dann_bleibt_sie_lesbar_und_schliessbar()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.PruefeHilfetexteAsync();
    }

    [Test]
    public async Task Wenn_ein_Abschnitt_ein_Kuerzel_anmeldet_dann_gilt_es_nur_im_Fenster_und_einmal()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenAufgabenAsync("Login reparieren");
        await using var seite = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await seite.PruefeProbeabschnittAsync();
    }
}
