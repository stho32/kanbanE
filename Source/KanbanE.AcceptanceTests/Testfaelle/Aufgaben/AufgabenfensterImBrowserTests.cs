using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00042 K3 bis K6 im Browser: Hot Path (Karte öffnet das Fenster) und Browser-Eigenes (Fokus, Zurück, Zwischenablage, Adresse, Textdarstellung);
// Matrixzeilen D aus Angriffsmatrix-I0099 im Namen.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AufgabenfensterImBrowserTests
{
    private const string Markup = "<img src=x onerror=\"window.__x=1\">";

    [Test]
    public async Task K3_D14_Wenn_mi_auf_die_Karte_klickt_dann_oeffnet_das_Fenster_ohne_das_Board_neu_zu_lesen_und_Esc_Schliessen_und_Zurueck_schliessen_es()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        seite.VergissApiAnfragen();

        await fenster.KlickeKarteAsync("Login reparieren");

        await fenster.IstOffenAsync();
        Assert.That(await fenster.IstModalAsync(), Is.True);
        await seite.Boardsicht.AdresseEndetAufAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
        await fenster.FokusLiegtImFensterAsync();
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        await fenster.ZeigtPlatzierungenAsync("EntwicklungIn Arbeit");
        await fenster.ZeigtZustaendigeAsync("mi Mira Imhof");
        Assert.That(seite.Leseanfragen, Is.EqualTo(1), "das Board wurde nur beim Öffnen der Seite gelesen");
        Assert.That(seite.ApiAnfragen.Where(IstLesenDerAufgabe), Is.EqualTo(new[] { $"GET /api/aufgaben/{fall.Login}" }));
        Assert.That(await fenster.FokusBleibtBeimTabbenImFensterAsync(6), Is.True, "Tab bleibt im Fenster");

        await fenster.DrueckeEscapeAsync();
        await fenster.IstZuAsync();
        await seite.Boardsicht.AdresseEndetAufAsync("#/board/entwicklung");
        await fenster.FokusLiegtAufDerKarteAsync("Login reparieren");

        await fenster.KlickeKarteAsync("Login reparieren");
        await fenster.IstOffenAsync();
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        await fenster.KlickeSchliessenAsync();
        await fenster.IstZuAsync();
        await fenster.FokusLiegtAufDerKarteAsync("Login reparieren");

        await fenster.DrueckeEnterAufDerKarteAsync("Rechnung prüfen");
        await fenster.IstOffenAsync();
        await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await fenster.ZurueckAsync();
        await fenster.IstZuAsync();
        await seite.Boardsicht.AdresseEndetAufAsync("#/board/entwicklung");
        await fenster.FokusLiegtAufDerKarteAsync("Rechnung prüfen");

        Assert.That(seite.Leseanfragen, Is.EqualTo(1), "Schließen und Zurück lesen das Board nicht neu");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K3_Wenn_mi_die_Karte_20_Pixel_zieht_dann_oeffnet_kein_Fenster_und_ein_anderes_Board_wird_neu_gelesen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        seite.VergissApiAnfragen();

        await fenster.ZieheKarteAsync("Login reparieren", 20);
        await seite.Boardsicht.AdresseEndetAufAsync("#/board/entwicklung");
        await fenster.IstZuAsync();
        Assert.That(seite.ApiAnfragen.Where(anfrage => anfrage.StartsWith("GET /api/aufgaben/", StringComparison.Ordinal)), Is.Empty);

        await fenster.KlickeKarteAsync("Login reparieren");
        await fenster.IstOffenAsync();
        await seite.OeffneAsync("/#/board/personal");
        await fenster.IstZuAsync();
        Assert.That(seite.Leseanfragen, Is.EqualTo(2), "Positivkontrolle: der Wechsel auf ein anderes Board liest neu");
    }

    public enum Geste
    {
        Tippen,
        Wackeln4Pixel,
        Ziehen5Pixel,
        Ziehen20Pixel,
        Halten500Millisekunden
    }

    public enum Nutzer
    {
        Mi,
        Jb
    }

    public static IEnumerable<TestCaseData> Gesten()
    {
        foreach (var nutzer in Enum.GetValues<Nutzer>())
        {
            foreach (var geste in Enum.GetValues<Geste>())
            {
                yield return new TestCaseData(nutzer, geste).SetName($"K3_UX1_{nutzer}_{geste}");
            }
        }
    }

    [TestCaseSource(nameof(Gesten))]
    public async Task K3_UX1_Nur_ein_kurzer_Tipp_ohne_Ziehen_oeffnet_das_Fenster_fuer_Mitglied_und_Eingeladenen(Nutzer nutzer, Geste geste)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = nutzer == Nutzer.Mi ? await fall.GegebenMiImBrowserAsync() : await fall.GegebenJbImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        seite.VergissApiAnfragen();

        var (pixel, halten) = geste switch
        {
            Geste.Tippen => (0, 0),
            Geste.Wackeln4Pixel => (4, 0),
            Geste.Ziehen5Pixel => (5, 0),
            Geste.Ziehen20Pixel => (20, 0),
            Geste.Halten500Millisekunden => (0, 500),
            _ => throw new ArgumentOutOfRangeException(nameof(geste), geste, "Unbekannte Geste.")
        };
        await fenster.DrueckeAufDieKarteAsync("Login reparieren", pixel, halten);

        var gelesen = new[] { $"GET /api/aufgaben/{fall.Login}" };
        if (geste is Geste.Tippen or Geste.Wackeln4Pixel)
        {
            await fenster.IstOffenAsync();
            await seite.Boardsicht.AdresseEndetAufAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
            await fenster.ZeigtKopfAsync("#1", "Login reparieren");
            Assert.That(seite.ApiAnfragen.Where(IstLesenDerAufgabe), Is.EqualTo(gelesen));
            return;
        }

        await seite.WarteEinenZeichenschrittAsync();
        await fenster.IstZuAsync();
        await seite.Boardsicht.AdresseEndetAufAsync("#/board/entwicklung");
        Assert.That(seite.ApiAnfragen.Where(anfrage => anfrage.StartsWith("GET /api/aufgaben/", StringComparison.Ordinal)), Is.Empty);
    }

    [Test]
    public async Task K3_UX2_Der_Dialog_heisst_beim_Laden_bei_404_und_Lesefehler_Aufgabe_und_nach_dem_Lesen_Nummer_und_Titel_getrennt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;

        await fenster.VerzoegereDasLesenAsync(fall.Login.ToString(), 3000);
        await fenster.KlickeKarteAsync("Login reparieren");
        await fenster.ZeigtZustandAsync("Aufgabe lädt …");
        await fenster.GenauEinSichtbarerDialogHeisstAsync("Aufgabe");
        await seite.HebeAlleUmleitungenAufAsync();

        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Gehalt}");
        await fenster.ZeigtZustandAsync("Aufgabe nicht gefunden");
        await fenster.GenauEinSichtbarerDialogHeisstAsync("Aufgabe");

        await fenster.LasseDasLesenScheiternAsync(Leseausfall.Serverfehler);
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        await fenster.ZeigtLesefehlerAsync();
        await fenster.GenauEinSichtbarerDialogHeisstAsync("Aufgabe");

        await fenster.HebeDieUmleitungAufAsync();
        await fenster.KlickeErneutVersuchenAsync();
        await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await fenster.GenauEinSichtbarerDialogHeisstAsync("entwicklung#2 Rechnung prüfen");
    }

    [Test]
    public async Task K3_S2_Nach_Klick_und_Schliessen_fuehrt_Zurueck_aus_dem_Board_heraus_und_nicht_in_einen_Zwischenstand()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;

        await fenster.KlickeKarteAsync("Login reparieren");
        await fenster.IstOffenAsync();
        await fenster.KlickeSchliessenAsync();
        await fenster.IstZuAsync();
        await fenster.KlickeKarteAsync("Rechnung prüfen");
        await fenster.IstOffenAsync();
        await fenster.DrueckeEscapeAsync();
        await fenster.IstZuAsync();

        Assert.That(await fenster.AdresseNachZurueckAsync(), Does.Not.Contain("#/board/entwicklung"), "ein Öffnen und Schließen hinterlässt keinen Verlaufseintrag");
    }

    [Test]
    public async Task K4_D10_Der_kopierte_Link_entsteht_aus_Ursprung_Board_und_kleiner_Kennung_auch_bei_Zusatz_und_Grossschreibung_der_Adresse()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync($"/?x=1#/board/entwicklung/aufgabe/{fall.Login.ToString().ToUpperInvariant()}");
        var fenster = seite.Aufgabenfenster;
        await fenster.IstOffenAsync();
        await fenster.ErlaubeDieZwischenablageAsync(fall.Ursprung);

        await fenster.KopiereDenLinkAsync();
        await fenster.ZeigtKopierausgangAsync("Link kopiert");

        Assert.That(await fenster.ZwischenablageAsync(fall.Ursprung), Is.EqualTo($"{fall.Ursprung}/#/board/entwicklung/aufgabe/{fall.Login}"));
    }

    [Test]
    public async Task K3_K4_D10_D12_Wenn_mi_den_Link_kopiert_dann_oeffnet_jb_als_Eingeladener_dasselbe_Fenster_und_den_fremden_Link_als_nicht_gefunden()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login) + "?x=1", "seite-nicht-gefunden");
        await mi.OeffneAsync(AufgabeLesen.Fensteradresse(fall.Login));
        var fenster = mi.Aufgabenfenster;
        await fenster.IstOffenAsync();
        await fenster.ErlaubeDieZwischenablageAsync(fall.Ursprung);

        await fenster.OeffneDasMenueMitDerTastaturAsync();
        await fenster.DrueckeEscapeAsync();
        await fenster.MenueIstZuAsync();
        await fenster.IstOffenAsync();
        await fenster.KopiereDenLinkAsync();
        await fenster.ZeigtKopierausgangAsync("Link kopiert");
        var link = await fenster.ZwischenablageAsync(fall.Ursprung);

        Assert.That(link, Is.EqualTo($"{fall.Ursprung}/#/board/entwicklung/aufgabe/{fall.Login}"));
        await using var jb = await fall.GegebenJbImBrowserAsync(link[fall.Ursprung.Length..]);
        await jb.Aufgabenfenster.IstOffenAsync();
        await jb.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await jb.NeuLadenAsync();
        await jb.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await jb.Aufgabenfenster.KlickeSchliessenAsync();
        await jb.Boardsicht.AdresseEndetAufAsync("#/board/entwicklung");
        await jb.Aufgabenfenster.FokusLiegtAufDerKarteAsync("Login reparieren");
        await jb.Aufgabenfenster.KlickeKarteAsync("Rechnung prüfen");
        await jb.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");

        await jb.OeffneAsync(AufgabeLesen.Fensteradresse(fall.Gehalt));
        await jb.Aufgabenfenster.ZeigtZustandAsync("Aufgabe nicht gefunden");
        Assert.That(await jb.Aufgabenfenster.FenstertextAsync(), Does.Not.Contain("Gehalt").And.Not.Contain("Personal").And.Not.Contain("personal"));

        await fenster.VerweigereDieZwischenablageAsync();
        await fenster.KopiereDenLinkAsync();
        await fenster.ZeigtKopierausgangAsync("Kopieren nicht möglich. Kopiere den Link aus der Adressleiste.");
    }

    [Test]
    public async Task K4_D4_D6_B0477_Wenn_die_Adresse_keine_gueltige_Kennung_oder_ein_fremdes_Board_nennt_dann_ruft_die_Seite_keine_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var login = fall.Login.ToString();
        string[] ungueltige =
        [
            "/#/board/entwicklung/aufgabe/xyz", $"/#/board/entwicklung/aufgabe/{fall.Login:N}", "/#/board/entwicklung/aufgabe/../../api",
            "/#/board/entwicklung/aufgabe/%2e%2e/%2e%2e/api", $"/#/board/entwicklung/aufgabe/{login}/x", $"/#/board/entwicklung/aufgabe/{login}?x=1",
            $"/#/board/entwicklung/aufgabe/{login}%0A", "/#/board/entwicklung/aufgabe/%3Cimg%3E", "/#/board/entwicklung/aufgabe/",
            $"/#/board/entwicklung/aufgabe/{login}/aufgabe/{fall.Gehalt}", $"/#/board/entwicklung/aufgabe/{{{login}}}"
        ];

        foreach (var adresse in ungueltige)
        {
            seite.VergissApiAnfragen();
            await seite.OeffneAsync(adresse);
            await seite.Boardsicht.IstImZustandAsync("seite-nicht-gefunden");
            await seite.Aufgabenfenster.IstZuAsync();
            Assert.That(seite.ApiAnfragen.Where(anfrage => anfrage.StartsWith("GET /api/aufgaben", StringComparison.Ordinal)), Is.Empty, adresse);
        }

        foreach (var board in new[] { "personal", "gibtsnicht" })
        {
            seite.VergissApiAnfragen();
            await seite.OeffneAsync($"/#/board/{board}/aufgabe/{login}");
            await seite.Boardsicht.IstImZustandAsync("board-nicht-gefunden");
            await seite.Aufgabenfenster.IstZuAsync();
            Assert.That(seite.ApiAnfragen.Where(anfrage => anfrage.StartsWith("GET /api/aufgaben", StringComparison.Ordinal)), Is.Empty, board);
        }

        seite.VergissApiAnfragen();
        await seite.OeffneAsync(AufgabeLesen.Fensteradresse(fall.Login).ToUpperInvariant().Replace("/#/BOARD/ENTWICKLUNG/AUFGABE/", "/#/board/entwicklung/aufgabe/",
            StringComparison.Ordinal));
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        Assert.That(seite.ApiAnfragen.Count(anfrage => anfrage == $"GET /api/aufgaben/{login}"), Is.EqualTo(1),
            "Positivkontrolle: die gültige Kennung ruft genau einmal, klein");
        Assert.That(await seite.Aufgabenfenster.ZielDerAdresseAsync("#/board/entwicklung/aufgabe/" + login.ToUpperInvariant()),
            Is.EqualTo($"{{\"art\":\"board\",\"slug\":\"entwicklung\",\"aufgabe\":\"{login}\"}}"));
        Assert.That(await seite.Aufgabenfenster.ZielDerAdresseAsync("#/board/entwicklung"), Is.EqualTo("{\"art\":\"board\",\"slug\":\"entwicklung\",\"aufgabe\":\"\"}"));
        Assert.That(await seite.Aufgabenfenster.ZielDerAdresseAsync($"#/board/entwicklung/aufgabe/{login}\n"), Is.EqualTo("{\"art\":\"unbekannt\"}"));
        Assert.That(await seite.Aufgabenfenster.ZielDerAdresseAsync($"#/board/entwicklung/aufgabe/{login[..35]}０"), Is.EqualTo("{\"art\":\"unbekannt\"}"));
    }

    [Test]
    public async Task K5_D7_Wenn_der_Server_langsam_antwortet_scheitert_oder_abmeldet_dann_zeigt_das_Fenster_laedt_Fehler_und_nie_eine_fruehere_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;

        await fenster.VerzoegereDasLesenAsync(fall.Login.ToString(), 2000);
        await fenster.KlickeKarteAsync("Login reparieren");
        await fenster.ZeigtZustandAsync("Aufgabe lädt …");
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");

        await seite.HebeAlleUmleitungenAufAsync();
        await fenster.VerzoegereDasLesenAsync(fall.Rechnung.ToString(), 1500);
        var spaeteAntwort = fenster.WarteAufDieAntwortAsync(fall.Rechnung.ToString());
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        await fenster.ZeigtZustandAsync("Aufgabe lädt …");
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        await (await spaeteAntwort).FinishedAsync();
        await seite.WarteEinenZeichenschrittAsync();
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        Assert.That(await fenster.FenstertextAsync(), Does.Not.Contain("Rechnung"), "die späte Antwort von #2 zeichnet nichts");
        await seite.HebeAlleUmleitungenAufAsync();
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");

        foreach (var ausfall in new[] { Leseausfall.Serverfehler, Leseausfall.Netzabbruch })
        {
            await fenster.LasseDasLesenScheiternAsync(ausfall);
            await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
            await fenster.ZeigtLesefehlerAsync();
            Assert.That(await fenster.FenstertextAsync(), Does.Not.Contain("Rechnung"), ausfall.ToString());
            await fenster.HebeDieUmleitungAufAsync();
            await fenster.KlickeErneutVersuchenAsync();
            await fenster.ZeigtKopfAsync("#1", "Login reparieren");
            await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
            await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        }

        await fall.BeendeDieSitzungAsync(seite);
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
        await seite.WarteAufAnmeldeseiteAsync();
        await fenster.IstZuAsync();
        Assert.That(await fenster.FenstertextAsync(), Does.Not.Contain("Rechnung").And.Not.Contain("Login"), "D8: nach dem Abmelden steht nichts mehr im Fenster");
        await fall.MeldeMiImBrowserWiederAnAsync(seite);
        await fenster.IstOffenAsync();
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
    }

    [Test]
    public async Task K6_D1_Wenn_Titel_Board_Spalte_und_Name_Markup_tragen_dann_steht_alles_als_Text_und_kein_Skript_laeuft()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var slug = await fall.GegebenMiHatDasBoardAsync("Fremdtext");
        var aufgabe = await fall.GegebenEineAufgabeAsync(Markup + " Titel", slug, "mi");
        await fall.GegebenDasBoardHeisstAsync(slug, Markup + " Board");
        await fall.GegebenDieSpalteHeisstAsync(slug, "In Arbeit", Markup + " Spalte");
        await fall.GegebenMiHeisstAsync(Markup + " Name");
        var ohneZustaendige = await fall.GegebenEineAufgabeAsync(new string('W', 200));
        await using var seite = await fall.GegebenMiImBrowserAsync($"/#/board/{slug}/aufgabe/{aufgabe}");
        var fenster = seite.Aufgabenfenster;

        await fenster.IstOffenAsync();
        await fenster.ZeigtKopfAsync("#1", Markup + " Titel");
        await fenster.ZeigtPlatzierungenAsync(Markup + " Board" + Markup + " Spalte");
        await fenster.ZeigtZustaendigeAsync("mi " + Markup + " Name");
        Assert.That(await fenster.ElementeImFensterAsync("img"), Is.Zero);
        Assert.That(await fenster.SkriptLiefAsync(), Is.False);
        Assert.That(await fenster.FenstertextAsync(), Does.Contain(Markup), "Positivkontrolle: die Marke steht als Text im Fenster");

        await seite.OeffneAsync(AufgabeLesen.Fensteradresse(ohneZustaendige));
        await fenster.ZeigtNiemandZustaendigAsync();
        foreach (var breite in new[] { 360, 320 })
        {
            await fenster.SetzeBreiteAsync(breite);
            Assert.That(await fenster.ScrolltWaagerechtAsync(), Is.False, $"{breite} px");
        }
    }

    [Test]
    public async Task B0479_Wenn_sich_ein_Abschnitt_anmeldet_dann_zeigt_der_Rahmen_ihn_unter_der_Ansicht_Inhalt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;

        await fenster.MeldeEinenAbschnittAnAsync("probe", "Probeabschnitt");
        await fenster.KlickeKarteAsync("Login reparieren");

        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        Assert.That(await fenster.AbschnittstextAsync("probe"), Is.EqualTo("Probeabschnitt"));
        Assert.That(await fenster.FenstertextAsync(), Does.Contain("Inhalt"));
    }

    [Test]
    public async Task D9_Wenn_mi_unter_Passwortpflicht_eine_Fensteradresse_oeffnet_dann_steht_die_Pflichtseite_und_kein_Fenster()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        await fenster.KlickeKarteAsync("Login reparieren");
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");

        await fall.GegebenMiStehtUnterPasswortpflichtAsync();
        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");

        await seite.PruefePflichtseiteAsync(AnmeldenUndAbmelden.Mi);
        await fenster.IstZuAsync();
        Assert.That(await fenster.FenstertextAsync(), Does.Not.Contain("Login").And.Not.Contain("Rechnung").And.Not.Contain("nicht gefunden"));
    }

    // Die Aufgabe selbst wird genau einmal gelesen; Abschnitte mit eigener Ressource (Kommentare, I0105) lesen ihren Weg darunter.
    private static bool IstLesenDerAufgabe(string anfrage) =>
        System.Text.RegularExpressions.Regex.IsMatch(anfrage, "^GET /api/aufgaben/[^/?]+$");
}
