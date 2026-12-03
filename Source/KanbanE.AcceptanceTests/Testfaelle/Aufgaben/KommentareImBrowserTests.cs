using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00049 K4–K6 im Browser: Hot Path (kommentieren K4) und Browser-Eigenes (Fremdtext und Senke K5, Sendesperre, Fehler, Esc, Rückfrage,
// zweite Sitzung K6); Zeilen der Angriffsmatrix I0105 (D1, D2, F1–F5, G1–G6, B7) im Namen.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KommentareImBrowserTests
{
    [Test]
    public async Task K4_Wenn_mi_zweizeilig_mit_Strg_Enter_kommentiert_dann_ein_POST_der_Kommentar_unten_fett_Feld_leer_mit_Fokus_und_nach_Neuladen_ebenso()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, "Erster"), "Erster", "mi");
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Login, "Zweiter"), "Zweiter", "sa");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.ZeigtAnzahlAsync(2);
        seite.VergissApiAnfragen();

        await kommentare.KlickeInsFeldAsync();
        await kommentare.SchreibeAsync("Erledigt,");
        await kommentare.DrueckeAsync("Enter");
        await kommentare.SchreibeAsync("**siehe** Verlauf");
        await kommentare.DrueckeAsync("Control+Enter");

        await kommentare.ZeigtAnzahlAsync(3);
        Assert.That(seite.ApiAnfragen.Where(Kommentarabschnitt.IstAnhaengen).ToArray(), Has.Length.EqualTo(1));
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Erster", "Zweiter", "Erledigt,siehe Verlauf" }));
        Assert.That(await kommentare.ElementeImLetztenAsync("br"), Is.EqualTo(1), "zweizeilig");
        Assert.That(await kommentare.TextImLetztenAsync("strong"), Is.EqualTo("siehe"));
        var koepfe = await kommentare.KoepfeAsync();
        Assert.That(koepfe[2], Does.Match(@"^mi Mira Imhof\d{2}\.\d{2}\.\d{4}, \d{2}:\d{2} Uhr$"));
        Assert.That(await kommentare.FeldwertAsync(), Is.Empty);
        await kommentare.FokusLiegtImFeldAsync();
        await kommentare.ZeigtStatusAsync("Kommentar gesendet.");
        Assert.That(await fall.KommentarzeilenVonAsync(fall.Login),
            Does.EndWith($"~Erledigt,\n**siehe** Verlauf|{await fall.BenutzerIdAsync("mi")}|{await fall.PersonIdAsync("mi")}"),
            "Benutzer und Person von mi stehen am Kommentar, beide aus der Datenbank gelesen");

        await seite.NeuLadenAsync();
        await kommentare.ZeigtAnzahlAsync(3);
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Erster", "Zweiter", "Erledigt,siehe Verlauf" }));
        Assert.That(await kommentare.ElementeImLetztenAsync("br"), Is.EqualTo(1));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task K4_Wenn_mi_nach_einem_langen_Kommentar_mit_Strg_Enter_sendet_dann_bleibt_das_leere_Feld_fokussiert_und_im_sichtbaren_Bereich(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var lang = new string('x', 400) + "\n\n```\nzeile eins\nzeile zwei\n```\n\n| Spalte | Wert |\n|---|---|\n| A | B |";
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(await fall.MiAsync(), fall.Login, lang), lang, "mi");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.SetzeFenstergroesseAsync(1120, 768);
        await kommentare.StelleDasFarbschemaEinAsync(dunkel);
        await kommentare.ZeigtAnzahlAsync(1);
        await kommentare.ErreicheDasFeldPerTabAsync();
        await kommentare.SchreibeAsync("Erledigt,");
        await kommentare.DrueckeAsync("Enter");
        await kommentare.SchreibeAsync("zweite Zeile");

        await kommentare.DrueckeAsync("Control+Enter");

        await kommentare.ZeigtStatusAsync("Kommentar gesendet.");
        await kommentare.ZeigtAnzahlAsync(2);
        Assert.That(await kommentare.FeldwertAsync(), Is.Empty);
        await kommentare.FokusLiegtImFeldAsync();
        await kommentare.FeldIstVollstaendigSichtbarAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task K6_F2_Wenn_Erstantwort_und_Sendeantwort_in_jeder_Reihenfolge_eintreffen_dann_steht_Zuerst_vor_Danach_je_genau_einmal(bool lesenKommtZuerst)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(await fall.MiAsync(), fall.Login, "Zuerst vorhanden"), "Zuerst vorhanden", "mi");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Brett, "board");
        var kommentare = seite.Kommentare;
        await kommentare.HalteDasNaechsteLesenAnAsync();
        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await kommentare.HatFeldAsync();

        if (lesenKommtZuerst)
        {
            kommentare.GibDasGehalteneLesenFrei();
            await kommentare.ZeigtAnzahlAsync(1);
        }

        await kommentare.FuegeEinAsync("Erst danach gesendet");
        await kommentare.DrueckeAsync("Control+Enter");
        await kommentare.WarteAufDieAntwortDesSendensAsync();
        await kommentare.ZeigtStatusAsync("Kommentar gesendet.");
        kommentare.GibDasGehalteneLesenFrei();

        await kommentare.ZeigtAnzahlAsync(2);
        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Zuerst vorhanden", "Erst danach gesendet" }));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K6_Wenn_das_erste_Lesen_noch_aussteht_dann_sagt_der_Status_Kommentare_werden_geladen_und_danach_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(await fall.MiAsync(), fall.Login, "Schon da"), "Schon da", "mi");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Brett, "board");
        var kommentare = seite.Kommentare;
        await kommentare.HalteDasNaechsteLesenAnAsync();

        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await kommentare.ZeigtStatusAsync("Kommentare werden geladen …");
        kommentare.GibDasGehalteneLesenFrei();

        await kommentare.ZeigtAnzahlAsync(1);
        await kommentare.ZeigtStatusAsync("");
    }

    [Test]
    public async Task K6_F6_Wenn_ein_Nachlesen_ansteht_und_das_Lesen_scheitert_dann_liest_die_naechste_Meldung_genau_einmal_nach()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.HatFeldAsync();
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await kommentare.HalteDasNaechsteLesenAnAsync(mitFehler: true);

        await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Login, "Eins");
        await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Login, "Zwei");
        await Task.Delay(1000);
        kommentare.GibDasGehalteneLesenFrei();
        await kommentare.ZeigtStatusAsync("Die Kommentare konnten nicht geladen werden.");
        await kommentare.HebeUmleitungenAufAsync();
        seite.VergissApiAnfragen();
        await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Login, "Drei");

        await kommentare.ZeigtAnzahlAsync(3);
        await Task.Delay(1000);
        Assert.That(seite.ApiAnfragen.Count(anfrage => anfrage.StartsWith("GET /api/aufgaben/", StringComparison.Ordinal) && anfrage.EndsWith("/kommentare", StringComparison.Ordinal)),
            Is.EqualTo(1), "ein Lesen für die Meldung, kein überzähliges Nachlesen aus dem gescheiterten Lauf");
    }

    [Test]
    public async Task K4_Wenn_mi_nur_Leerraum_sendet_jb_nur_liest_und_keine_Kommentare_da_sind_dann_Meldung_ohne_Aufruf_kein_Feld_und_Leerzustand()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.ZeigtLeerzustandAsync();
        await kommentare.ZeigtKeineMeldungAsync();
        seite.VergissApiAnfragen();

        foreach (var leer in new[] { "   ", " ", "​" })
        {
            await kommentare.FuegeEinAsync(leer);
            await kommentare.DrueckeAsync("Control+Enter");
            await kommentare.ZeigtMeldungAmFeldAsync("Gib einen Kommentar ein.");
            Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo(leer), "die Eingabe bleibt stehen");
        }

        Assert.That(seite.ApiAnfragen.Where(Kommentarabschnitt.IstAnhaengen), Is.Empty, "nichts gesendet");
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(await fall.MiAsync(), fall.Login, "Erster"), "Erster", "mi");
        await using var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await jb.Kommentare.ZeigtAnzahlAsync(1);
        await jb.Kommentare.HatKeinFeldAsync();
        await kommentare.HatFeldAsync();
    }

    [Test]
    public async Task D1_D2_Wenn_Browser_und_Server_dieselbe_Eingabetabelle_pruefen_dann_entscheiden_sie_jede_Zeile_gleich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.HatFeldAsync();
        var mi = await fall.MiAsync();
        string[] leere =
        [
            "", "   ", "\n\t ", " 　", "​", "­", "﻿", "‏", "᠎", "\u0085", " ",
            "\U000E0020\U000E0020\U000E0020", "\U0001D173", "‮"
        ];
        string[] nichtLeere = [".", "ㅤ", "⠀", "͏", "️", "a​"];

        var abweichungen = new List<string>();
        foreach (var text in leere.Concat(nichtLeere))
        {
            var browserLeer = await kommentare.IstLeerImBrowserAsync(text);
            var server = await fall.WennKommentiertWirdAsync(mi, fall.Login, text);
            var serverLeer = server.Inhalt == "{\"fehler\":\"kommentar.leer\"}";
            var erwartetLeer = leere.Contains(text);
            if (browserLeer != erwartetLeer || serverLeer != erwartetLeer)
            {
                abweichungen.Add($"{string.Join(",", text.EnumerateRunes().Select(zeichen => zeichen.Value.ToString("X4")))}: Browser {browserLeer}, Server {server.Status}");
            }
        }

        Assert.That(abweichungen, Is.Empty);
        Assert.That(await kommentare.CodepunkteImBrowserAsync(string.Concat(Enumerable.Repeat("😀", 20_000))), Is.EqualTo(20_000));
        Assert.That(await kommentare.CodepunkteImBrowserAsync(string.Concat(Enumerable.Repeat("a\r\n", 10_000))), Is.EqualTo(20_000));
    }

    [Test]
    public async Task D2_Wenn_mi_an_der_Grenze_einfuegt_dann_zaehlt_das_Feld_Codepunkte_sperrt_darueber_und_schneidet_nichts_ab()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        var lachende = string.Concat(Enumerable.Repeat("😀", 20_000));

        await kommentare.FuegeEinAsync(lachende);
        await kommentare.ZaehlerZeigtAsync("20 000 von 20 000 Zeichen");
        await kommentare.KommentierenIstGesperrtAsync(false);
        await kommentare.FuegeEinAsync(lachende + "a");
        await kommentare.ZaehlerZeigtAsync("20 001 von 20 000 Zeichen");
        await kommentare.ZeigtMeldungAmFeldAsync("Der Kommentar darf höchstens 20 000 Zeichen haben.");
        await kommentare.KommentierenIstGesperrtAsync(true);
        seite.VergissApiAnfragen();
        await kommentare.DrueckeAsync("Control+Enter");
        await kommentare.KlickeKommentierenTrotzSperreAsync();

        Assert.That(await kommentare.FeldwertAsync(), Has.Length.EqualTo(40_001), "kein Abschneiden");
        Assert.That(seite.ApiAnfragen.Where(Kommentarabschnitt.IstAnhaengen), Is.Empty);
    }

    private static string[] Belegliste() =>
    [
        "<img src=x onerror=\"window.__x=1\">", "<script>window.__x=1</script>", "<svg onload=\"window.__x=1\">", "<iframe srcdoc=\"x\">",
        "[x](javascript:alert(1))", "[x](jav&#x61;script:alert(1))", "![b](https://x.example/y.png)", "<!-- k -->", "<style>*{display:none}</style>",
        "<meta http-equiv=refresh content=\"0;url=//boese.example\">", "<base href=//boese.example>", "<form action=//boese.example><button>x</button></form>",
        "[x](data:text/html,x)", "[x](//evil.example)", "<details open ontoggle=\"window.__x=1\">", "[a](https://a.example/\"onmouseover=\"window.__x=1)",
        "**sa** Superadmin · 02.12.2026, 10:00 Uhr\n\n---\n\nFreigegeben.", "# Kommentare", "[Positiv](https://example.org)"
    ];

    [Test]
    public async Task K5_G1_G2_G3_G4_Wenn_feindliche_Kommentare_und_ein_feindlicher_Name_im_Fenster_stehen_dann_nur_Text_erlaubte_Elemente_und_sichere_Links()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenMiHeisstAsync("<b>x</b><img src=x onerror=\"window.__x=1\">");
        var mi = await fall.MiAsync();
        foreach (var text in Belegliste())
        {
            AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, text), text, "mi");
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        seite.Beschreibung.HoereAufDialoge();
        seite.Beschreibung.BeobachteFremdeAnfragen(fall.Ursprung);

        await kommentare.ZeigtAnzahlAsync(Belegliste().Length);

        Assert.That(await kommentare.FremdeElementeUndAttributeAsync(), Is.Empty, "nur die feste Liste, jeder Link http(s) mit noopener");
        Assert.That(await seite.Aufgabenfenster.SkriptLiefAsync(), Is.False);
        Assert.That(await kommentare.BilderAsync(), Is.Zero);
        Assert.That(await kommentare.LinksAsync(), Is.EqualTo(2), "Positivkontrolle: https://example.org und die kodierte https-Adresse werden Links");
        Assert.That(seite.Beschreibung.Dialoge, Is.Empty);
        Assert.That(seite.Beschreibung.FremdeAnfragen, Is.Empty, "nichts wird nachgeladen");
        var koepfe = await kommentare.KoepfeAsync();
        Assert.That(koepfe, Is.All.StartsWith("mi <b>x</b><img src=x onerror=\"window.__x=1\">"), "Name als Text (G3)");
        Assert.That(await kommentare.TexteAsync(), Has.Some.EqualTo("<img src=x onerror=\"window.__x=1\">"), "Markup als Text");
        Assert.That(await kommentare.KopfStehtAusserhalbDesTextsAsync(), Is.True, "Kopf in eigenem Element, nicht nachahmbar (G4)");
    }

    [Test]
    public async Task K5_L1_Wenn_120_Kommentare_da_sind_dann_stehen_71_bis_120_und_Fruehere_laedt_21_bis_70_darueber_mit_Fokus_auf_dem_ersten_neuen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieKommentareAsync(fall.Login, "mi", "K", 120);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;

        await kommentare.ZeigtAnzahlAsync(50);
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(AufgabeLesen.Nummerntexte("K", 71, 50)));
        await kommentare.FuegeEinAsync("Entwurf bleibt");
        await kommentare.ZeigeFruehereAsync();

        await kommentare.ZeigtAnzahlAsync(100);
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(AufgabeLesen.Nummerntexte("K", 21, 100)));
        await kommentare.FokusLiegtAufDemKommentarAsync("K21");
        await kommentare.ZeigeFruehereAsync();
        await kommentare.ZeigtAnzahlAsync(120);
        await kommentare.FokusLiegtAufDemKommentarAsync("K1");
        await kommentare.KeinKnopfFuerFruehereAsync();
        Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo("Entwurf bleibt"));
    }

    [Test]
    public async Task K6_F1_F4_Wenn_ein_langsamer_Server_zweimal_ausgeloest_wird_und_mi_waehrenddessen_schliesst_dann_ein_POST_Sperre_sichtbar_und_die_spaete_Antwort_zeigt_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.HatFeldAsync();
        await kommentare.VerzoegereDasSendenAsync(2000);
        seite.VergissApiAnfragen();

        await kommentare.FuegeEinAsync("Einmal");
        await kommentare.DrueckeAsync("Control+Enter");
        await kommentare.DrueckeAsync("Control+Enter");
        await kommentare.FeldIstGesperrtAsync();
        await kommentare.KommentierenIstGesperrtAsync(true);
        await kommentare.KnopfHeisstAsync("Sendet …");
        await kommentare.ZeigtSendestatusAsync("Kommentar wird gesendet …");
        await kommentare.KlickeKommentierenTrotzSperreAsync();
        await kommentare.ZeigtAnzahlAsync(1);
        Assert.That(seite.ApiAnfragen.Where(Kommentarabschnitt.IstAnhaengen).ToArray(), Has.Length.EqualTo(1));

        await kommentare.FuegeEinAsync("Spät");
        await kommentare.DrueckeAsync("Control+Enter");
        await seite.Aufgabenfenster.DrueckeEscapeAsync();
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await seite.Aufgabenfenster.IstZuAsync();
        await kommentare.WarteAufDieAntwortDesSendensAsync();
        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(await seite.Aufgabenfenster.FenstertextAsync(), Does.Not.Contain("Spät"), "die späte Antwort zeichnet nichts");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K6_Wenn_mi_mit_Entwurf_Esc_drueckt_dann_ist_er_ohne_Aufruf_verworfen_das_Fenster_offen_und_ein_zweites_Esc_schliesst()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.HatFeldAsync();
        seite.VergissApiAnfragen();

        await kommentare.KlickeInsFeldAsync();
        await kommentare.SchreibeAsync("verworfen");
        await kommentare.DrueckeAsync("Escape");

        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(await kommentare.FeldwertAsync(), Is.Empty);
        await kommentare.FokusLiegtImFeldAsync();
        Assert.That(seite.ApiAnfragen.Where(Kommentarabschnitt.IstAnhaengen), Is.Empty);
        await kommentare.DrueckeAsync("Escape");
        await seite.Aufgabenfenster.IstZuAsync();
    }

    [TestCase(false, 0)]
    [TestCase(false, 1000)]
    [TestCase(true, 0)]
    [TestCase(true, 1000)]
    public async Task K6_Wenn_mi_nach_Neuladen_zwei_Entwuerfe_nacheinander_mit_Esc_verwirft_dann_bleibt_das_Fenster_beide_Male_offen_das_leere_Feld_fokussiert_und_erst_Esc_ohne_Entwurf_schliesst(
        bool mitKlick, int pauseMillisekunden)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.HatFeldAsync();
        await seite.NeuLadenAsync();
        await kommentare.HatFeldAsync();
        seite.VergissApiAnfragen();

        foreach (var entwurf in new[] { "Erster Entwurf", "Zweiter Entwurf" })
        {
            if (mitKlick)
            {
                await kommentare.KlickeInsFeldAsync();
            }
            else
            {
                await kommentare.ErreicheDasFeldPerTabAsync();
            }

            await kommentare.SchreibeAsync(entwurf);
            await kommentare.DrueckeAsync("Escape");
            await Task.Delay(pauseMillisekunden);

            await seite.Aufgabenfenster.IstOffenAsync();
            Assert.That(await kommentare.FeldwertAsync(), Is.Empty, entwurf);
            await kommentare.FokusLiegtImFeldAsync();
        }

        Assert.That(seite.ApiAnfragen.Where(Kommentarabschnitt.IstAnhaengen), Is.Empty);
        await kommentare.DrueckeAsync("Escape");
        await seite.Aufgabenfenster.IstZuAsync();
    }

    public enum Schliessweg
    {
        Kreuz,
        ZurueckTaste
    }

    private static IEnumerable<Schliessweg> Schliesswege() => Enum.GetValues<Schliessweg>();

    [TestCaseSource(nameof(Schliesswege))]
    public async Task K6_Wenn_mi_mit_Entwurf_das_Fenster_verlaesst_dann_fragt_es_mit_Zeile_2_Fokus_auf_Weiter_bearbeiten_und_Verwerfen_fuehrt_den_Wunsch_aus(
        Schliessweg weg)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var kommentare = seite.Kommentare;
        var fenster = seite.Aufgabenfenster;
        await fenster.KlickeKarteAsync("Login reparieren");
        await kommentare.HatFeldAsync();
        seite.Beschreibung.HoereAufDialoge();
        await kommentare.KlickeInsFeldAsync();
        await kommentare.SchreibeAsync("Halber Satz");

        await VerlasseAsync(fenster, weg);

        await kommentare.ZeigtRueckfrageAsync("Dein Kommentar ist noch nicht gesendet.");
        await kommentare.FokusLiegtAufAsync("Weiter bearbeiten");
        await fenster.IstOffenAsync();
        await kommentare.KlickeAsync("Weiter bearbeiten");
        await kommentare.KeineRueckfrageAsync();
        await kommentare.FokusLiegtImFeldAsync();
        Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo("Halber Satz"));
        await VerlasseAsync(fenster, weg);
        await kommentare.KlickeAsync("Entwurf verwerfen");
        await fenster.IstZuAsync();
        Assert.That(seite.Beschreibung.Dialoge, Is.Empty, "keine zweite Rückfrage des Browsers");
    }

    private static async Task VerlasseAsync(Aufgabenfenster fenster, Schliessweg weg)
    {
        switch (weg)
        {
            case Schliessweg.Kreuz:
                await fenster.KlickeSchliessenAsync();
                return;
            case Schliessweg.ZurueckTaste:
                await fenster.ZurueckAsync();
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(weg));
        }
    }

    [Test]
    public async Task K6_F2_F3_Wenn_der_Superadmin_waehrend_des_Entwurfs_kommentiert_dann_erscheint_es_genau_einmal_unten_und_der_Entwurf_bleibt_Zeichen_fuer_Zeichen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.HatFeldAsync();
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await kommentare.KlickeInsFeldAsync();
        await kommentare.SchreibeAsync("Mein **Entwurf**");

        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Login, "Bitte prüfen"), "Bitte prüfen", "sa");

        await kommentare.ZeigtAnzahlAsync(1);
        await kommentare.ZeigtStatusAsync("Neuer Kommentar hinzugefügt.");
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Bitte prüfen" }));
        Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo("Mein **Entwurf**"));
        await kommentare.FokusLiegtImFeldAsync();
        await kommentare.DrueckeAsync("Control+Enter");
        await kommentare.ZeigtAnzahlAsync(2);
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Login, "Bitte prüfen"), "Bitte prüfen", "sa");
        await kommentare.ZeigtAnzahlAsync(3);
        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Bitte prüfen", "Mein Entwurf", "Bitte prüfen" }),
            "der eigene genau einmal nach Antwort und Meldung, gleiche Texte mit verschiedenen Ids zweimal");
    }

    [Test]
    public async Task K6_A1_Wenn_mi_mit_Kommentarentwurf_die_Ansicht_wechselt_dann_verschwindet_der_Abschnitt_der_Entwurf_bleibt_Neues_kommt_dazu_und_Schliessen_fragt_im_Inhalt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        var ansichten = seite.Ansichten;
        await kommentare.HatFeldAsync();
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await kommentare.KlickeInsFeldAsync();
        await kommentare.SchreibeAsync("Halber **Satz**");

        await ansichten.WaehleAsync("Zeiten");
        await ansichten.IstGewaehltAsync("Zeiten");
        await kommentare.FeldIstVerborgenAsync();
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Login, "Während Zeiten"), "Während Zeiten", "sa");
        await ansichten.WaehleAsync("Inhalt");
        await kommentare.ZeigtAnzahlAsync(1);
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Während Zeiten" }));
        Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo("Halber **Satz**"), "der Entwurf überlebt Hin und Zurück");

        await ansichten.WaehleAsync("Zeiten");
        await seite.Aufgabenfenster.DrueckeEscapeAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await ansichten.IstGewaehltAsync("Inhalt");
        await kommentare.ZeigtRueckfrageAsync("Dein Kommentar ist noch nicht gesendet.");
        await kommentare.FokusLiegtAufAsync("Weiter bearbeiten");
        await kommentare.KlickeAsync("Weiter bearbeiten");
        Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo("Halber **Satz**"));
        await kommentare.DrueckeAsync("Control+Enter");
        await kommentare.ZeigtAnzahlAsync(2);
        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Während Zeiten", "Halber Satz" }));
    }

    private static IEnumerable<TestCaseData> Ausgaenge()
    {
        yield return new TestCaseData(Kommentarausgang.Serverfehler,
            "Das Senden konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten. Prüfe in der Liste, ob der Kommentar schon angekommen ist, bevor du erneut sendest.");
        yield return new TestCaseData(Kommentarausgang.Abbruch,
            "Das Senden konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten. Prüfe in der Liste, ob der Kommentar schon angekommen ist, bevor du erneut sendest.");
        yield return new TestCaseData(Kommentarausgang.RechtFehlt, "Du darfst diese Aufgabe nicht mehr kommentieren. Dein Entwurf bleibt erhalten.");
        yield return new TestCaseData(Kommentarausgang.AufgabeWeg, "Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.");
        yield return new TestCaseData(Kommentarausgang.TextUngueltig, "Der Text enthält ein ungültiges Zeichen. Prüfe deine Eingabe.");
    }

    [TestCaseSource(nameof(Ausgaenge))]
    public async Task K6_F5_Wenn_das_Senden_nicht_gelingt_dann_bleibt_der_Entwurf_mit_der_Meldung_ohne_stilles_Wiederholen_und_erneutes_Senden_gelingt(
        Kommentarausgang ausgang, string meldung)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.HatFeldAsync();
        await kommentare.BeantworteDasSendenMitAsync(ausgang);
        seite.VergissApiAnfragen();

        await kommentare.FuegeEinAsync("Mein Bericht");
        await kommentare.DrueckeAsync("Control+Enter");

        await kommentare.ZeigtMeldungAmFeldAsync(meldung);
        Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo("Mein Bericht"));
        await kommentare.FokusLiegtImFeldAsync();
        Assert.That(seite.ApiAnfragen.Where(Kommentarabschnitt.IstAnhaengen).ToArray(), Has.Length.EqualTo(1), "kein stilles Wiederholen");
        await kommentare.HebeUmleitungenAufAsync();
        await kommentare.DrueckeAsync("Control+Enter");
        await kommentare.ZeigtAnzahlAsync(1);
        Assert.That(await kommentare.FeldwertAsync(), Is.Empty);
    }

    [Test]
    public async Task B7_G6_Wenn_jb_das_Recht_in_der_Leseantwort_faelscht_dann_weist_der_Server_ab_der_Entwurf_bleibt_und_nichts_landet_im_Browserspeicher()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        var kommentare = jb.Kommentare;
        var echteLeseantwort = await fall.WennGelesenWirdAsync(await fall.JbAsync(), fall.Login.ToString());
        await kommentare.FaelscheDasBearbeitungsrechtAsync(echteLeseantwort.Inhalt);
        await jb.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await kommentare.HatFeldAsync();

        await kommentare.FuegeEinAsync("Marke-Kommentar-105");
        await kommentare.DrueckeAsync("Control+Enter");

        await kommentare.ZeigtMeldungAmFeldAsync("Du darfst diese Aufgabe nicht mehr kommentieren. Dein Entwurf bleibt erhalten.");
        Assert.That(await kommentare.FeldwertAsync(), Is.EqualTo("Marke-Kommentar-105"));
        Assert.That(await fall.KommentarbestandVonAsync(fall.Login), Does.EndWith("|0"));
        Assert.That(await kommentare.BrowserspeicherAsync(), Does.Not.Contain("Marke"));
    }

    [Test]
    public async Task H2_Wenn_lange_Kommentare_und_Namen_bei_360_und_320_Pixeln_stehen_dann_scrollt_das_Fenster_nicht_waagerecht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenMiHeisstAsync("Victoria Alexandra Winterstein-Waldemarshausen-Überlänge");
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, new string('x', 400)), new string('x', 400), "mi");
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, "```\n" + new string('c', 300) + "\n```"),
            "```\n" + new string('c', 300) + "\n```", "mi");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var kommentare = seite.Kommentare;
        await kommentare.ZeigtAnzahlAsync(2);

        foreach (var breite in new[] { 360, 320 })
        {
            await seite.Aufgabenfenster.SetzeBreiteAsync(breite);
            Assert.That(await kommentare.ScrolltDasFensterWaagerechtAsync(), Is.False, $"{breite} px");
        }
    }
}
