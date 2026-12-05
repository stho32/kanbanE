using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00043 K1–K7 und K11 im Browser: Hot Path (lesen K1, bearbeiten K5) und Browser-Eigenes (DOM-Sicherheit, Darstellung, Zähler,
// Sendesperre, Konflikt, Rückfrage); Zeilen der Angriffsmatrix I0102 (G, H, I) im Namen.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class BeschreibungImBrowserTests
{
    private const string BeschreibungK1 = """
        <script>window.__x=1</script> **fett**

        ## Plan

        | Schritt | Wer |
        | --- | --- |
        | Eingrenzen | mi |
        | Beheben | jb |

        - eins
          - zwei

        ```
        <b>x</b>
        ```

        [Doku](https://example.org)
        """;

    [Test]
    public async Task K1_G3_G10_Wenn_mi_das_Fenster_mit_Fremdtext_oeffnet_dann_steht_alles_formatiert_und_nichts_laeuft()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, BeschreibungK1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var fenster = seite.Aufgabenfenster;
        var beschreibung = seite.Beschreibung;

        await fenster.IstOffenAsync();
        await beschreibung.ZeigtStandAsync(2);

        Assert.That(await fenster.SkriptLiefAsync(), Is.False);
        Assert.That(await beschreibung.LesetextAsync(), Does.Contain("<script>window.__x=1</script>"));
        Assert.That(await beschreibung.TextVonAsync("strong"), Is.EqualTo("fett"));
        Assert.That(await beschreibung.TextVonAsync("h5"), Is.EqualTo("Plan"), "## liegt unter der Abschnittsüberschrift (h3)");
        Assert.That(await beschreibung.ElementeAsync("table thead th"), Is.EqualTo(2));
        Assert.That(await beschreibung.ElementeAsync("table tbody tr"), Is.EqualTo(2));
        Assert.That(await beschreibung.ElementeAsync("ul > li > ul > li"), Is.EqualTo(1));
        Assert.That(await beschreibung.TextVonAsync("pre code"), Is.EqualTo("<b>x</b>"));
        Assert.That(await beschreibung.ElementeAsync("b"), Is.Zero);
        Assert.That(await beschreibung.LinksAsync(), Is.EqualTo(new[] { "https://example.org/|_blank|noopener" }));
        Assert.That(await beschreibung.TextVonAsync("a"), Is.EqualTo("Doku (öffnet in einem neuen Tab)"));
        Assert.That(await beschreibung.AuswahlUeberDenTextAsync(), Does.Contain("fett"), "Positivkontrolle: auswählbar");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K3_Wenn_die_Aufgabe_keine_Beschreibung_hat_dann_sehen_mi_und_jb_den_Leerzustand_und_nur_mi_den_Stift()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await using var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");

        await mi.Beschreibung.ZeigtLeerzustandAsync(mitStift: true);
        await jb.Beschreibung.ZeigtLeerzustandAsync(mitStift: false);
    }

    private static string[] Belegliste() =>
    [
        "[x](javascript:alert(1))", "[x](JaVaScRiPt:alert(1))", "[x](jav&#x61;script:alert(1))", "[x](data:text/html,x)", "[x](//evil.example)",
        "[x](mailto:a@b.example)", "![b](https://x.example/y.png)", "<img src=x onerror=\"window.__x=1\">", "<!-- k -->",
        "<script>window.__x=1</script>", "<svg onload=\"window.__x=1\">", "<iframe srcdoc=\"x\">", "<a href=\"javascript:window.__x=1\">x</a>",
        "<style>*{display:none}</style>", "<meta http-equiv=refresh content=\"0;url=//boese.example\">", "<base href=//boese.example>",
        "<form action=//boese.example><button>x</button></form>", "<details open ontoggle=\"window.__x=1\">", "&lt;script&gt;", "&#60;script&#62;",
        "<https://a.example>", "<math><mtext><table><mglyph><style>Text", "<template>Text</template>", "<noscript><p title=\"</noscript>Text",
        "<![CDATA[Text", "[a](java\tscript:Text)", "[a](java​script:Text)", "[a](javascript%3AText)", "[a](vbscript:Text)",
        "[a](file:///etc/passwd)", "[a](https://user:pw@a.example/)", "[a](https://a.example/\"onmouseover=\"window.__x=1)", "[a](/api/aufgaben)",
        "[a](#/board/personal)", "[a](https://exa‮mple.org)", "[a][1]\n[1]: javascript:Text", "| L | P |\n| --- | --- |\n| [a](https://example.org) | <b>T</b> |",
        "[Positiv](https://example.org)"
    ];

    [Test]
    public async Task K2_G1_G2_G4_Wenn_jede_feindliche_Beschreibung_der_Belegliste_im_Fenster_steht_dann_nur_erlaubte_Elemente_und_sichere_Links()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        beschreibung.HoereAufDialoge();
        await seite.Aufgabenfenster.IstOffenAsync();
        beschreibung.BeobachteFremdeAnfragen(fall.Ursprung);
        await beschreibung.WarteBisDerStromOffenIstAsync();

        var befunde = new List<string>();
        var links = 0;
        foreach (var (text, nummer) in Belegliste().Select((text, nummer) => (text, nummer)))
        {
            var version = await fall.GegebenDieBeschreibungAsync(fall.Login, text);
            await beschreibung.ZeigtStandAsync(version);
            befunde.AddRange((await beschreibung.FremdeElementeUndAttributeAsync()).Select(befund => $"{nummer}: {befund}"));
            links += await beschreibung.ElementeAsync("a");
        }

        Assert.That(befunde, Is.Empty, "jedes Element aus der festen Liste, jeder Link http(s) mit Rechner, target und noopener");
        Assert.That(await seite.Aufgabenfenster.SkriptLiefAsync(), Is.False);
        Assert.That(beschreibung.Dialoge, Is.Empty);
        Assert.That(beschreibung.FremdeAnfragen, Is.Empty, "nichts wird nachgeladen");
        Assert.That(links, Is.GreaterThanOrEqualTo(2), "Positivkontrolle: https://example.org wird ein Link");
        Assert.That(await beschreibung.LinksAsync(), Is.EqualTo(new[] { "https://example.org/|_blank|noopener" }));
    }

    [Test]
    public async Task K4_H2_H3_H5_Wenn_grosse_Beschreibungen_bei_360_und_320_Pixeln_stehen_dann_scrollt_nur_die_Huelle_und_ein_werfender_Abschnitt_bleibt_in_seinem_Platz()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var fenster = seite.Aufgabenfenster;
        var beschreibung = seite.Beschreibung;
        await fenster.IstOffenAsync();
        await beschreibung.WarteBisDerStromOffenIstAsync();
        var kopfzeile = "|" + string.Join("|", Enumerable.Repeat("a", 50)) + "|\n|" + string.Join("|", Enumerable.Repeat("-", 50)) + "|\n";
        var zeile = "|" + string.Join("|", Enumerable.Repeat("a", 50)) + "|\n";
        var tabelle99 = kopfzeile + string.Concat(Enumerable.Repeat(zeile, 99));
        var tabelle100 = kopfzeile + string.Concat(Enumerable.Repeat(zeile, 100));
        var listen = string.Concat(Enumerable.Range(0, 8).Select(ebene => new string(' ', ebene * 2) + "- Ebene " + ebene + "\n"));
        var grosse = new[] { tabelle99, listen, new string('*', 20_000), new string('x', 20_000), "```\n" + new string('y', 19_990) + "\n```" };

        foreach (var breite in new[] { 360, 320 })
        {
            await fenster.SetzeBreiteAsync(breite);
            foreach (var text in grosse)
            {
                var version = await fall.GegebenDieBeschreibungAsync(fall.Login, text);
                await beschreibung.ZeigtStandAsync(version);
                Assert.That(await beschreibung.AlleElementeAsync(), Is.LessThanOrEqualTo(text.Length), $"{breite}: Elemente ≤ Eingabezeichen");
                Assert.That(await beschreibung.ScrolltDasFensterWaagerechtAsync(), Is.False, $"{breite}: nur Tabelle bzw. Code scrollen");
            }
        }

        await fall.GegebenDieBeschreibungAsync(fall.Login, tabelle99);
        await beschreibung.ZeigtStandAsync(12);
        Assert.That(await beschreibung.ElementeAsync("tbody tr"), Is.EqualTo(99), "50 × 99 als Tabelle (E7)");
        await fall.GegebenDieBeschreibungAsync(fall.Login, tabelle100);
        await beschreibung.ZeigtStandAsync(13);
        Assert.That(await beschreibung.ElementeAsync("table"), Is.Zero, "50 × 100 über MAX_ZELLEN als Text (E7)");
        await fenster.DrueckeEscapeAsync();
        await fenster.IstZuAsync();

        await beschreibung.MeldeWerfendenAbschnittAnAsync();
        await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Login)[1..]);
        await fenster.IstOffenAsync();
        await beschreibung.ZeigtAbschnittsfehlerAsync("probe");
        await fenster.ZeigtPlatzierungenAsync("EntwicklungIn Arbeit");
        await beschreibung.ZeigtStandAsync(13);
        await beschreibung.LasseDenRendererWerfenAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "**roh**");
        await beschreibung.ZeigtStandAsync(14);
        await beschreibung.ZeigtStatusAsync("Die Formatierung konnte nicht angezeigt werden. Hier ist der Originaltext.");
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("**roh**"));
        await fenster.DrueckeEscapeAsync();
        await fenster.IstZuAsync();
    }

    [Test]
    public async Task K4_UX1_Wenn_mi_bei_320_Pixeln_mit_Tab_durch_breite_Tabelle_und_Codeblock_geht_dann_erreicht_Tab_beide_Huellen_sichtbar_und_Pfeiltasten_scrollen_sie()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var spalten = string.Join("|", Enumerable.Range(1, 20).Select(spalte => "S" + spalte));
        var trenner = string.Join("|", Enumerable.Repeat("---", 21));
        var werte = string.Join("|", Enumerable.Repeat("w", 20));
        var breit = $"|{spalten}|Link|\n|{trenner}|\n|{werte}|[Doku](https://example.org)|\n\n```\n{new string('y', 300)}\n```";
        await fall.GegebenDieBeschreibungAsync(fall.Login, breit);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await seite.Aufgabenfenster.SetzeBreiteAsync(320);
        await beschreibung.ZeigtStandAsync(2);
        var vorherBreiter = await beschreibung.ScrolltDasFensterWaagerechtAsync();

        await beschreibung.FokussiereDenStiftAsync();
        var folge = new List<string>();
        for (var schritt = 0; schritt < 3; schritt++)
        {
            await beschreibung.DrueckeAsync("Tab");
            folge.Add(await beschreibung.FokusAsync());
        }

        await beschreibung.DrueckeAsync("ArrowRight");
        await beschreibung.DrueckeAsync("ArrowRight");
        var codeGescrollt = await beschreibung.WaagerechtGescrolltAsync();
        await beschreibung.DrueckeAsync("Shift+Tab");
        await beschreibung.DrueckeAsync("Shift+Tab");
        var zurueck = await beschreibung.FokusAsync();
        await beschreibung.DrueckeAsync("ArrowRight");
        await beschreibung.DrueckeAsync("ArrowRight");
        var tabelleGescrollt = await beschreibung.WaagerechtGescrolltAsync();

        Assert.That(folge, Is.EqualTo(new[] { "region:Tabelle", "a:Doku (öffnet in einem neuen Tab)", "region:Codeblock" }));
        Assert.That(codeGescrollt, Is.GreaterThan(0), "Pfeiltaste scrollt den Codeblock");
        Assert.That(zurueck, Is.EqualTo("region:Tabelle"));
        Assert.That(tabelleGescrollt, Is.GreaterThan(0), "Pfeiltaste scrollt die Tabelle");
        Assert.That(vorherBreiter, Is.False, "vor dem Scrollen: nur die Hüllen sind breit");
        Assert.That(await beschreibung.ScrolltDasFensterWaagerechtAsync(), Is.False, "nach dem Scrollen: nur die Hüllen scrollen");
    }

    [Test]
    public async Task K5_Wenn_mi_mit_dem_Stift_anhaengt_und_Strg_Enter_drueckt_dann_ein_PATCH_mit_Stand_fett_Fokus_am_Stift_und_Esc_verwirft_ohne_zu_senden()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var fenster = seite.Aufgabenfenster;
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(2);
        seite.VergissApiAnfragen();

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FokusLiegtImFeldAsync();
        Assert.That(await fenster.FokusBleibtBeimTabbenImFensterAsync(8), Is.True, "Tab bleibt im Fenster, auch mit Feld");
        await beschreibung.HaengeAnAsync("\n\n**Termin**: Freitag");
        await beschreibung.DrueckeAsync("Control+Enter");

        await beschreibung.ZeigtStandAsync(3);
        Assert.That(await beschreibung.TextVonAsync("strong"), Is.EqualTo("Termin"));
        await beschreibung.FokusLiegtAufDemStiftAsync();
        Assert.That(seite.ApiAnfragen.Where(Beschreibungsabschnitt.IstPatch).ToArray(), Has.Length.EqualTo(1));
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("3|## Plan\n\n**Termin**: Freitag|2"));

        await seite.NeuLadenAsync();
        await beschreibung.ZeigtStandAsync(3);
        Assert.That(await beschreibung.TextVonAsync("strong"), Is.EqualTo("Termin"));
        seite.VergissApiAnfragen();
        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.HaengeAnAsync(" verworfen");
        await beschreibung.DrueckeAsync("Escape");
        await fenster.IstOffenAsync();
        await beschreibung.FokusLiegtAufDemStiftAsync();
        Assert.That(await beschreibung.LesetextAsync(), Does.Not.Contain("verworfen"));
        Assert.That(seite.ApiAnfragen.Where(Beschreibungsabschnitt.IstPatch), Is.Empty);
        await beschreibung.DrueckeAsync("Escape");
        await fenster.IstZuAsync();
    }

    [Test]
    public async Task K6_D1_I2_Wenn_mi_an_der_Grenze_einfuegt_und_ein_langsamer_Server_doppelt_ausgeloest_wird_dann_zaehlt_der_Zaehler_Codepunkte_und_es_geht_ein_PATCH()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(1);
        var lachende = string.Concat(Enumerable.Repeat("😀", 20_000));

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync(lachende);
        await beschreibung.ZaehlerZeigtAsync("20 000 von 20 000 Zeichen");
        await beschreibung.SpeichernIstGesperrtAsync(false);
        await beschreibung.HaengeAnAsync("a");
        await beschreibung.ZaehlerZeigtAsync("20 001 von 20 000 Zeichen");
        await beschreibung.ZeigtMeldungAsync("Die Beschreibung darf höchstens 20 000 Zeichen haben.");
        await beschreibung.SpeichernIstGesperrtAsync(true);
        await beschreibung.FuegeEinAsync(new string('b', 25_000));
        Assert.That(await beschreibung.FeldwertAsync(), Has.Length.EqualTo(25_000), "kein Abschneiden");
        await beschreibung.FuegeEinAsync(lachende);
        seite.VergissApiAnfragen();
        await beschreibung.VerzoegereDasSpeichernAsync(2000);

        await beschreibung.DrueckeAsync("Control+Enter");
        await beschreibung.DrueckeAsync("Control+Enter");
        await beschreibung.FeldIstGesperrtAsync();
        await beschreibung.DoppelklickeSpeichernAsync(force: true);
        await beschreibung.ZeigtStatusAsync("Beschreibung wird gespeichert …");
        await beschreibung.ZeigtStandAsync(2);
        Assert.That(seite.ApiAnfragen.Where(Beschreibungsabschnitt.IstPatch).ToArray(), Has.Length.EqualTo(1));
        Assert.That(await fall.BestandVonAsync(fall.Login), Does.StartWith("2|😀"));
    }

    [Test]
    public async Task K6_UX2_Wenn_mi_Speichern_per_Tab_und_Enter_ausloest_dann_bleibt_der_Fokus_waehrend_des_Sendens_sichtbar_im_Dialog_und_danach_am_Stift()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(1);
        await beschreibung.VerzoegereDasSpeichernAsync(2000);

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Per Tastatur");
        await beschreibung.DrueckeAsync("Tab");
        await beschreibung.DrueckeAsync("Tab");
        await beschreibung.FokusLiegtAufAsync("Speichern");
        seite.VergissApiAnfragen();
        await beschreibung.DrueckeAsync("Enter");
        await beschreibung.ZeigtStatusAsync("Beschreibung wird gespeichert …");
        var waehrendDesSendens = await beschreibung.FokusAsync();
        await beschreibung.SpeichernIstGesperrtAsync(true);
        await beschreibung.VerwerfenIstGesperrtAsync(true);
        await beschreibung.DrueckeAsync("Enter");
        await beschreibung.DrueckeAsync("Escape");
        var nachEnterUndEsc = await beschreibung.FokusAsync();
        await beschreibung.DrueckeAsync("Shift+Tab");
        var aufVerwerfen = await beschreibung.FokusAsync();
        await beschreibung.DrueckeAsync("Enter");
        await beschreibung.ZeigtStatusAsync("Beschreibung wird gespeichert …");

        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.FokusLiegtAufDemStiftAsync();
        Assert.That(waehrendDesSendens, Is.EqualTo("button:Speichert …"), "sichtbarer Fokus im Dialog, nicht BODY");
        Assert.That(nachEnterUndEsc, Is.EqualTo("button:Speichert …"));
        Assert.That(aufVerwerfen, Is.EqualTo("button:Verwerfen"), "der gesperrte Verwerfen-Knopf bleibt erreichbar, Enter darauf verwirft nicht");
        Assert.That(await beschreibung.FokusAsync(), Is.EqualTo("button:Beschreibung bearbeiten"), "danach sichtbar am Stift");
        Assert.That(seite.ApiAnfragen.Where(Beschreibungsabschnitt.IstPatch).ToArray(), Has.Length.EqualTo(1), "der gesperrte Knopf sendet nicht noch einmal");
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Per Tastatur"));
    }

    [TestCase(400, """{"fehler":"beschreibung.ungueltig"}""", "Der Text enthält ein ungültiges Zeichen. Prüfe deine Eingabe.")]
    [TestCase(403, """{"fehler":"recht.fehlt"}""", "Du darfst diese Beschreibung nicht mehr ändern. Dein Entwurf bleibt erhalten.")]
    [TestCase(404, """{"fehler":"aufgabe.nicht-gefunden"}""", "Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.")]
    [TestCase(413, """{"fehler":"anfrage.zu-gross"}""", "Die Beschreibung darf höchstens 20 000 Zeichen haben.")]
    [TestCase(500, "{}", "Das Speichern konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.")]
    [TestCase(0, "", "Das Speichern konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.")]
    public async Task K6_I5_Wenn_der_Server_abweist_oder_ausfaellt_dann_bleibt_der_Entwurf_mit_Meldung_und_erneutes_Speichern_gelingt(int status, string koerper,
        string wortlaut)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(1);
        await beschreibung.BeantworteDasSpeichernMitAsync(status, koerper);

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Mein Entwurf");
        await beschreibung.DrueckeAsync("Control+Enter");

        await beschreibung.ZeigtMeldungAsync(wortlaut);
        await beschreibung.FokusLiegtImFeldAsync();
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Mein Entwurf"));
        await beschreibung.HebeUmleitungenAufAsync();
        await beschreibung.KlickeAsync("Speichern");
        await beschreibung.ZeigtStandAsync(2);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Mein Entwurf"));
    }

    [Test]
    public async Task K6_I3_Wenn_mi_das_Fenster_waehrend_des_Sendens_schliesst_und_eine_andere_Aufgabe_oeffnet_dann_zeichnet_die_spaete_Antwort_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var fenster = seite.Aufgabenfenster;
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(1);
        await beschreibung.VerzoegereDasSpeichernAsync(1500);

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Spät-Marke");
        var spaeteAntwort = beschreibung.WarteAufDieAntwortDesSpeichernsAsync();
        await beschreibung.DrueckeAsync("Control+Enter");
        await fenster.KlickeSchliessenAsync();
        await fenster.IstZuAsync();
        await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Rechnung)[1..]);
        await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await beschreibung.ZeigtLeerzustandAsync(mitStift: true);

        await spaeteAntwort;
        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("2|Spät-Marke|1"), "Positivkontrolle: die späte Antwort kam an");
        await beschreibung.ZeigtLeerzustandAsync(mitStift: true);
        Assert.That(await fenster.FenstertextAsync(), Does.Not.Contain("Spät-Marke"));
    }

    [Test]
    public async Task K7_I6_Wenn_der_Superadmin_waehrend_des_Entwurfs_speichert_dann_Hinweis_Entwurf_bleibt_409_mit_Wahl_und_ohne_Entwurf_erscheint_der_neue_Text()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.WarteBisDerStromOffenIstAsync();

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Fassung von mi");
        await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Neu von sa");
        await beschreibung.ZeigtStatusAsync("Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.");
        await beschreibung.FokusLiegtImFeldAsync();
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Fassung von mi"));

        await beschreibung.DrueckeAsync("Control+Enter");
        await beschreibung.ZeigtMeldungAsync("Die Beschreibung wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Text.");
        await beschreibung.KnoepfeHeissenAsync("Neu laden", "Meine Fassung speichern");
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Fassung von mi"));
        await beschreibung.KlickeAsync("Meine Fassung speichern");
        await beschreibung.ZeigtStandAsync(4);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Fassung von mi"));

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Zweiter Entwurf");
        await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Neu von sa");
        await beschreibung.ZeigtStatusAsync("Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.");
        await beschreibung.KlickeAsync("Speichern");
        await beschreibung.KnoepfeHeissenAsync("Neu laden", "Meine Fassung speichern");
        await beschreibung.KlickeAsync("Neu laden");
        await beschreibung.ZeigtStandAsync(5);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Neu von sa"));

        await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Ohne Entwurf von sa");
        await beschreibung.ZeigtStandAsync(6);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Ohne Entwurf von sa"));
    }

    // R00084 K1, K2, K5: die Überlappung wird erzwungen, nicht über die Uhr: die Antwort zu Stand 6 bleibt gehalten, bis die Folgemeldungen
    // in der Seite angekommen sind (Zähler am Eingang des Fensters). Dann liest das Fenster genau zweimal und zeigt den letzten Stand.
    [TestCase(1, 200, TestName = "R00084_K2_Eine_Folgemeldung_waehrend_des_Nachlesens_dann_zwei_Lesungen_und_Stand_7")]
    [TestCase(3, 200, TestName = "R00084_K2_Drei_Folgemeldungen_waehrend_des_Nachlesens_dann_zwei_Lesungen_und_Stand_9")]
    [TestCase(1, 500, TestName = "R00084_K5_Antwortet_die_erste_Lesung_500_dann_liest_das_Fenster_trotzdem_nach_und_zeigt_Stand_7")]
    public async Task R00084_Wenn_Meldungen_waehrend_des_Nachlesens_eintreffen_dann_liest_das_Fenster_genau_zweimal_und_zeigt_den_letzten_Stand(
        int folgemeldungen, int ersteAntwort)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        for (var stand = 2; stand <= 5; stand++)
        {
            await fall.GegebenDieBeschreibungAsync(fall.Login, $"Vorbereitung {stand}");
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(5);
        await beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.BeobachteAufgabenmeldungenAsync(fall.Login);
        var halter = await seite.SteuereDieLeseantwortenDerAufgabeAsync(fall.Login);
        try
        {
            await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Stand sechs von sa");
            await halter.WarteAufAsync(1);
            for (var index = 1; index <= folgemeldungen; index++)
            {
                await fall.WennDerSuperadminSpeichertAsync(fall.Login, $"Folge {index} von sa");
                await seite.WarteAufAufgabenmeldungenAsync(index + 1);
            }

            Assert.That(halter.Lesungen, Is.EqualTo(1), "Keine zweite Lesung, solange die erste noch läuft");
            Assert.That(halter.Wartend, Is.EqualTo(1));
            halter.Gib(ersteAntwort);
            await halter.WarteAufAsync(1);
            halter.Gib();
            await seite.WarteAufDasEndeDesNachlesensAsync();
            await beschreibung.ZeigtStandAsync(6 + folgemeldungen);
            Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo($"Folge {folgemeldungen} von sa"));
            Assert.That(halter.Lesungen, Is.EqualTo(2), "Ein Nachlesen für alle Folgemeldungen, nicht eins je Meldung");
        }
        finally
        {
            halter.LasseAbJetztDurch();
        }
    }

    // R00084 K4: das Vorgemerkte gehört zur Ansicht; wechselt mi vor der Antwort zu #2, liest das Fenster #1 nicht mehr nach.
    [Test]
    public async Task R00084_K4_Wenn_mi_vor_der_Leseantwort_zu_Aufgabe_2_wechselt_dann_liest_das_Fenster_Aufgabe_1_nicht_mehr_nach()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.BeobachteAufgabenmeldungenAsync(fall.Login);
        var halter = await seite.SteuereDieLeseantwortenDerAufgabeAsync(fall.Login);
        try
        {
            await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Erste Änderung von sa");
            await halter.WarteAufAsync(1);
            await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Zweite Änderung von sa");
            await seite.WarteAufAufgabenmeldungenAsync(2);
            await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Rechnung)[1..]);
            await seite.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");

            halter.LasseAbJetztDurch();
            await seite.WarteAufDasEndeDesNachlesensAsync();
            Assert.That(halter.Lesungen, Is.EqualTo(1), "Das Vorgemerkte für #1 ist mit dem Wechsel verfallen");
            await seite.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        }
        finally
        {
            halter.LasseAbJetztDurch();
        }
    }

    // R00084 K3: ein eigener Entwurf überlebt das Vorgemerkte: Hinweis „geändert“, Feldwert Zeichen für Zeichen unverändert.
    [Test]
    public async Task R00084_K3_Wenn_sa_waehrend_der_Lesung_nach_der_eigenen_Speicherung_speichert_dann_Hinweis_und_der_Entwurf_von_mi_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.BeobachteAufgabenmeldungenAsync(fall.Login);
        var halter = await seite.SteuereDieLeseantwortenDerAufgabeAsync(fall.Login);
        try
        {
            await beschreibung.WaehleDenStiftAsync();
            await beschreibung.FuegeEinAsync("Fassung von mi");
            await beschreibung.DrueckeAsync("Control+Enter");
            await beschreibung.ZeigtStandAsync(3);
            await halter.WarteAufAsync(1);

            await beschreibung.WaehleDenStiftAsync();
            await beschreibung.FuegeEinAsync("Zweiter Entwurf");
            await fall.WennDerSuperadminSpeichertAsync(fall.Login, "Neu von sa");
            await seite.WarteAufAufgabenmeldungenAsync(2);
            halter.LasseAbJetztDurch();
            await seite.WarteAufDasEndeDesNachlesensAsync();
        }
        finally
        {
            halter.LasseAbJetztDurch();
        }

        await beschreibung.ZeigtStatusAsync("Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.");
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Zweiter Entwurf"));
    }

    public enum Linkaenderung
    {
        AbsatzDavor,
        NeuerLinkDavor,
        LinkEntfernt
    }

    [TestCaseSource(nameof(Linkaenderungen))]
    public async Task K7_UX3_Wenn_mi_den_Link_fokussiert_hat_und_sa_die_Beschreibung_aendert_dann_bleibt_der_Fokus_sichtbar_am_unveraenderten_Link_sonst_am_Stift(
        Linkaenderung aenderung)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "Erster Absatz\n\n[Doku](https://example.org)");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.WarteBisDerStromOffenIstAsync();
        await beschreibung.FokussiereDenStiftAsync();
        await beschreibung.DrueckeAsync("Tab");
        Assert.That(await beschreibung.FokusAsync(), Is.EqualTo("a:Doku (öffnet in einem neuen Tab)"), "Positivkontrolle vor der Änderung");

        var neu = aenderung switch
        {
            Linkaenderung.AbsatzDavor => "Geänderter Absatz\n\n[Doku](https://example.org)",
            Linkaenderung.NeuerLinkDavor => "[Vorher](https://example.org/vorher)\n\n[Doku](https://example.org)",
            _ => "Erster Absatz ohne Link"
        };
        await fall.WennDerSuperadminSpeichertAsync(fall.Login, neu);
        await beschreibung.ZeigtStandAsync(3);

        if (aenderung == Linkaenderung.LinkEntfernt)
        {
            Assert.That(await beschreibung.FokusAsync(), Is.EqualTo("button:Beschreibung bearbeiten"), "der Link ist weg: Fokus am Stift");
            return;
        }

        Assert.That(await beschreibung.FokusAsync(), Is.EqualTo("a:Doku (öffnet in einem neuen Tab)"));
        Assert.That(await beschreibung.EnterOeffnetAsync(), Is.EqualTo("https://example.org/"), "Enter bedient den Link");
    }

    private static IEnumerable<Linkaenderung> Linkaenderungen() => Enum.GetValues<Linkaenderung>();

    [Test]
    public async Task K7_Wenn_sa_zwischendurch_aendert_und_den_Ausgangstext_wiederherstellt_dann_speichert_mi_nach_dem_409_still_erneut()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.WarteBisDerStromOffenIstAsync();

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Fassung von mi");
        await fall.WennDerSuperadminSpeichertAsync(fall.Login, "X");
        await fall.WennDerSuperadminSpeichertAsync(fall.Login, "## Plan");
        await beschreibung.ZeigtStatusAsync("Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.");
        seite.VergissApiAnfragen();
        await beschreibung.DrueckeAsync("Control+Enter");

        await beschreibung.ZeigtStandAsync(5);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Fassung von mi"));
        Assert.That(seite.ApiAnfragen.Where(Beschreibungsabschnitt.IstPatch).ToArray(), Has.Length.EqualTo(2), "409, dann still mit Stand 4");
        Assert.That(await fall.BestandVonAsync(fall.Login), Does.StartWith("5|Fassung von mi|"));
        await beschreibung.FokusLiegtAufDemStiftAsync();
    }

    [TestCase(500)]
    [TestCase(404)]
    [TestCase(0)]
    public async Task K7_Wenn_das_Nachlesen_nach_409_scheitert_dann_bleibt_der_Entwurf_mit_Meldung_bedienbar_und_Speichern_gelingt_danach(int status)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(1);
        await beschreibung.BeantworteDasSpeichernMitAsync(409, """{"fehler":"version.veraltet"}""");
        await beschreibung.BeantworteDasNachlesenMitAsync(status);

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Entwurf bleibt");
        await beschreibung.DrueckeAsync("Control+Enter");

        await beschreibung.ZeigtMeldungAsync("Das Speichern konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.");
        await beschreibung.KnoepfeHeissenAsync("Verwerfen", "Speichern");
        await beschreibung.SpeichernIstGesperrtAsync(false);
        await beschreibung.FeldIstOffenAsync();
        await beschreibung.FokusLiegtImFeldAsync();
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Entwurf bleibt"));
        await beschreibung.HebeUmleitungenAufAsync();
        await beschreibung.KlickeAsync("Speichern");
        await beschreibung.ZeigtStandAsync(2);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Entwurf bleibt"));
    }

    public enum Schliessweg
    {
        Kreuz,
        Zurueck,
        AndereAufgabe
    }

    [TestCaseSource(nameof(Schliesswege))]
    public async Task K11_I4_Wenn_mi_mit_geaendertem_Entwurf_weggeht_dann_Rueckfrage_Adresse_bleibt_Weiter_stellt_her_und_Verwerfen_fuehrt_den_Wunsch_aus(Schliessweg weg)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        var beschreibung = seite.Beschreibung;
        beschreibung.HoereAufDialoge();
        await fenster.KlickeKarteAsync("Login reparieren");
        await beschreibung.ZeigtStandAsync(1);
        var adresse = $"#/board/entwicklung/aufgabe/{fall.Login}";
        seite.VergissApiAnfragen();

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Ungespeichert");
        await GeheWegAsync(seite, fall, weg);

        await fenster.IstOffenAsync();
        await beschreibung.ZeigtRueckfrageAsync();
        await beschreibung.FokusLiegtAufAsync("Weiter bearbeiten");
        await seite.Boardsicht.AdresseEndetAufAsync(adresse);
        await beschreibung.FeldIstGesperrtAsync();
        await beschreibung.SpeichernIstGesperrtAsync(true);
        await beschreibung.VerwerfenIstGesperrtAsync(true);
        await beschreibung.KlickeSpeichernTrotzSperreAsync();
        await beschreibung.KlickeVerwerfenTrotzSperreAsync();
        await beschreibung.ZeigtRueckfrageAsync();
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Ungespeichert"), "der gesperrte Verwerfen-Knopf verwirft nicht");
        await beschreibung.DrueckeAsync("Escape");
        await beschreibung.KeineRueckfrageAsync();
        await beschreibung.FokusLiegtImFeldAsync();
        await beschreibung.FeldIstOffenAsync();
        await beschreibung.SpeichernIstGesperrtAsync(false);
        await beschreibung.VerwerfenIstGesperrtAsync(false);
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Ungespeichert"));

        await GeheWegAsync(seite, fall, weg);
        await beschreibung.ZeigtRueckfrageAsync();
        await beschreibung.KlickeAsync("Entwurf verwerfen");
        if (weg == Schliessweg.AndereAufgabe)
        {
            await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
            await seite.Boardsicht.AdresseEndetAufAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");
        }
        else
        {
            await fenster.IstZuAsync();
            await seite.Boardsicht.AdresseEndetAufAsync("#/board/entwicklung");
        }

        Assert.That(seite.ApiAnfragen.Where(Beschreibungsabschnitt.IstPatch), Is.Empty, "nichts gesendet");
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("1|<keine>|0"));
        Assert.That(beschreibung.Dialoge, Is.Empty, "die Rückfrage ist inline, kein Browserdialog");
    }

    private static IEnumerable<Schliessweg> Schliesswege() => Enum.GetValues<Schliessweg>();

    private static async Task GeheWegAsync(Anmeldeseite seite, AufgabeLesen fall, Schliessweg weg)
    {
        switch (weg)
        {
            case Schliessweg.Kreuz:
                await seite.Aufgabenfenster.KlickeSchliessenAsync();
                return;
            case Schliessweg.Zurueck:
                await seite.Aufgabenfenster.ZurueckAsync();
                return;
            case Schliessweg.AndereAufgabe:
                await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Rechnung)[1..]);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(weg));
        }
    }

    [Test]
    public async Task K11_Wenn_der_Entwurf_gleich_dem_gespeicherten_ist_dann_schliesst_das_Kreuz_ohne_Rueckfrage_und_nur_ein_geaenderter_Entwurf_warnt_beim_Neuladen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var fenster = seite.Aufgabenfenster;
        var beschreibung = seite.Beschreibung;
        beschreibung.HoereAufDialoge();
        await beschreibung.ZeigtStandAsync(1);

        await beschreibung.WaehleDenStiftAsync();
        await seite.NeuLadenAsync();
        Assert.That(beschreibung.Dialoge, Is.Empty, "ohne Änderung kein beforeunload");
        await beschreibung.ZeigtStandAsync(1);
        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Marke-Entwurf-102");
        await seite.NeuLadenAsync();
        Assert.That(beschreibung.Dialoge, Is.EqualTo(new[] { "beforeunload" }));
        await beschreibung.ZeigtStandAsync(1);
        Assert.That(await beschreibung.BrowserspeicherUndAdresseAsync(), Does.Not.Contain("Marke-Entwurf"), "der Entwurf liegt nie im Browserspeicher");

        await beschreibung.WaehleDenStiftAsync();
        await fenster.KlickeSchliessenAsync();
        await fenster.IstZuAsync();
    }
}
