using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00089 K10–K13 im Browser (I0198 F0032, B0881–B0886): eine Teilaufgabe im Aufgabenfenster entfernen und rückgängig machen. Browser-Eigenes
// (Bedienung per Maus und Tastatur, Fokus, Ansage, Hinweis, Fremdtext, zweite Sitzung); die Wege selbst sind in F0031 geprüft. Zeilen der Angriffsmatrix
// I0198 (F1–F10) im Namen. Wortlaute stehen wörtlich im Test (Artboard D0011 #teilaufgaben-einzeln-*, PO #242).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabenEntfernenImBrowserTests
{
    private const string Geaendert = "Die Teilaufgabe wurde inzwischen geändert. Es wurde nichts entfernt.";
    private const string OhneRecht = "Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.";
    private const string NichtWiederherstellbar = "Die Teilaufgaben ließen sich nicht wiederherstellen.";
    private const string Unbestaetigt = "Das Speichern konnte nicht bestätigt werden. Die Sendereihe ist angehalten.";
    private const string NichtBestaetigt = "Das Entfernen konnte nicht bestätigt werden. Die Sendereihe ist angehalten.";
    private const string SchonEntfernt = "Diese Teilaufgabe wurde inzwischen entfernt.";
    private const string FremdEntfernt = "Diese Teilaufgabe wurde inzwischen entfernt.";

    [Test]
    public async Task K10_Wenn_mi_bei_langsamem_Server_per_Maus_an_B_Entfernen_waehlt_dann_ist_B_sofort_fort_ohne_Rueckfrage_genau_eine_Anfrage_und_nach_der_Antwort_steht_der_Hinweis()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        liste.ZaehleBrowserdialoge();
        await liste.BeobachteAsync(2000);

        await liste.WaehleEntfernenAsync("B");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZaehlerZeigtAsync("0/2");
        await liste.FokusLiegtImFeldAsync();
        await liste.KeineRueckfrageAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(liste.Loeschanfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen["B"]}?version=1" }),
            "F3, F4: genau eine Anfrage, Kennung aus dem Modell, Stand beim Senden");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.FokusLiegtImFeldAsync();
        await liste.HinweisHatKeinenFokusAsync();
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(1), "keine zweite Anfrage");
        Assert.That(liste.Browserdialoge, Is.Zero, "kein confirm, alert oder beforeunload");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Not.Contain("|B|").And.Contain("|A|").And.Contain("|C|"));
        Assert.That(await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung), Does.Contain("teilaufgabe.entfernt|{\"teilaufgabeId\":\"" + kennungen["B"] + "\",\"text\":\"B\""));
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtKeinenEntferntHinweisAsync();
    }

    // Positivkontrolle zum Zähler „keine Rückfrage“: ein offener Entwurf hält das Fenster beim Schließen sehr wohl mit einer Rückfrage auf.
    [Test]
    public async Task K10_Positivkontrolle_Wenn_ein_Entwurf_offen_ist_und_das_Fenster_geschlossen_wird_dann_kommt_eine_Rueckfrage()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");

        await liste.KlickeStiftAsync("A");
        await liste.SchreibeInsEditorfeldAsync("Geändert");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();

        await liste.ZeigtRueckfrageAsync("Deine Änderungen sind noch nicht gespeichert.");
    }

    [Test]
    public async Task K10_Wenn_mi_an_B_per_Tastatur_Menue_Pfeil_Enter_Entfernen_waehlt_dann_ist_B_ohne_Rueckfrage_fort_und_der_Fokus_liegt_im_Feld()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        liste.ZaehleBrowserdialoge();
        await liste.BeobachteAsync(2000);

        await liste.WaehleEntfernenPerTastaturAsync("B");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.FokusLiegtImFeldAsync();
        await liste.KeineRueckfrageAsync();
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.FokusLiegtImFeldAsync();
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(1));
        Assert.That(liste.Browserdialoge, Is.Zero);
    }

    [Test]
    public async Task K10_Wenn_im_Zeilenmenue_Esc_gedrueckt_wird_dann_schliesst_nur_das_Menue_und_nichts_wird_gesendet()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.BeobachteAsync(0);

        await liste.OeffneDasZeilenmenueAsync("B");
        await liste.DrueckeAsync("ArrowDown");
        await liste.DrueckeAsync("Escape");

        await liste.MenueIstGeschlossenAsync();
        await liste.GriffIstFokussiertAsync("B");
        await seite.Aufgabenfenster.IstOffenAsync();
        await liste.ZeigtZeilenAsync("A", "B");
        Assert.That(liste.Schreibadressen(), Is.Empty, "Esc im Menü ruft nichts auf");
    }

    [Test]
    public async Task K10_F10_Wenn_jb_eingeladen_ist_dann_gibt_es_kein_Entfernen_im_Abschnitt_und_mi_sieht_es_nicht_an_einer_Zeile_mit_eigenem_Entwurf()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B");
        await using (var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board"))
        {
            await jb.Teilaufgaben.ZeigtZeilenAsync("A", "B");
            await jb.Teilaufgaben.EntfernenFehltImGanzenAbschnittAsync();
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.MenuebietetEntfernenAnAsync("B", true);
        await liste.KlickeStiftAsync("B");
        await liste.EditorfeldIstFokussiertAsync();
        await liste.MenuebietetEntfernenAnAsync("B", false);
        await liste.MenuebietetEntfernenAnAsync("A", true);
        await liste.Editorfeld.FocusAsync();
        await liste.DrueckeAsync("Escape");
        await liste.KeinEditorAsync();
        await liste.MenuebietetEntfernenAnAsync("B", true);
    }

    [Test]
    public async Task K10_Wenn_ein_zweites_Entfernen_folgt_dann_ersetzt_es_den_Hinweis_und_Hinweis_schliessen_und_Esc_schliessen_nur_ihn()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);

        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.InstalliereUhrAsync();
        await liste.HalteDieUhrAnAsync();
        await liste.LasseDieUhrLaufenAsync(60_000);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.HinweisIstPerTabErreichbarAsync();

        await liste.WaehleEntfernenAsync("C");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „C“ entfernt.");
        Assert.That(await liste.AnzahlEntferntHinweiseAsync(), Is.EqualTo(1), "ein neues Entfernen ersetzt den Hinweis");

        await liste.KlickeHinweisSchliessenAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await liste.FokusLiegtImFeldAsync();
        await liste.ZeigtZeilenAsync("A");

        await liste.WaehleEntfernenAsync("A");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „A“ entfernt.");
        await liste.FokussiereRueckgaengigAsync();
        await liste.DrueckeAsync("Escape");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await liste.FokusLiegtImFeldAsync();
    }

    [Test]
    public async Task K10_Wenn_das_Fenster_geschlossen_oder_neu_geladen_wird_dann_gibt_es_den_Hinweis_nicht_mehr()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await seite.Aufgabenfenster.IstZuAsync();
        await seite.Aufgabenfenster.KlickeKarteAsync("Rechnung prüfen");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.KeinKnopfAsync("Rückgängig");
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtKeinenEntferntHinweisAsync();
    }

    [Test]
    public async Task K10_F1_Wenn_Texte_mit_Markdown_Markup_und_Laenge_entfernt_werden_dann_steht_der_Hinweis_gekuerzt_als_Text_und_der_Name_voll()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var sechzig = new string('x', 60);
        var einundsechzig = new string('y', 61);
        var smileys = string.Concat(Enumerable.Repeat("😀", 500));
        var bild = "<img src=x onerror=\"window.__x=1\">";
        await LegeAnAsync(fall, sechzig, einundsechzig, smileys, "**wichtig** [Doku](https://x.example)", bild);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtAnzahlAsync(5);
        await liste.BeobachteAsync(0);

        await liste.WaehleEntfernenAsync(sechzig);
        await liste.ZeigtEntferntHinweisAsync($"Teilaufgabe „{sechzig}“ entfernt.");

        await liste.WaehleEntfernenAsync(einundsechzig);
        await liste.ZeigtEntferntHinweisAsync($"Teilaufgabe „{einundsechzig[..60]}…“ entfernt.", $"Teilaufgabe „{einundsechzig}“ entfernt.");

        await liste.WaehleEntfernenAsync(smileys);
        var sichtbar = $"Teilaufgabe „{string.Concat(Enumerable.Repeat("😀", 60))}…“ entfernt.";
        await liste.ZeigtEntferntHinweisAsync(sichtbar, $"Teilaufgabe „{smileys}“ entfernt.");

        await liste.WaehleEntfernenBeiAnfangAsync("wichtig");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „wichtig Doku“ entfernt.");

        await liste.WaehleEntfernenAsync(bild);
        await liste.ZeigtEntferntHinweisAsync($"Teilaufgabe „{bild}“ entfernt.");
        Assert.That(await liste.AusfuehrungsfehlerImHinweisAsync(), Is.EqualTo("0 Elemente, window.__x=undefined"), "F1: nur Text");
    }

    [Test]
    public async Task K10_F3_F4_Wenn_der_Text_eine_fremde_Kennung_enthaelt_dann_traegt_Entfernen_und_Rueckgaengig_nur_die_Kennungen_des_Modells_und_des_Servers()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var c = await LegeAnAsync(fall, "C");
        var tueckisch = $"data-id=\"{c["C"]}\"";
        var kennungen = await LegeAnAsync(fall, tueckisch);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtAnzahlAsync(2);
        await liste.BeobachteAsync(0);

        await liste.WaehleEntfernenAsync(tueckisch);
        await liste.ZeigtEntferntHinweisAsync($"Teilaufgabe „{tueckisch}“ entfernt.");
        await liste.KlickeRueckgaengigAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();

        Assert.That(liste.Loeschanfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen[tueckisch]}?version=1" }));
        Assert.That(liste.Wiederherstellkoerper(), Is.EqualTo(new[] { JsonSerializer.Serialize(new { teilaufgaben = new[] { kennungen[tueckisch] } }) }));
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain(kennungen[tueckisch]).And.Contain(c["C"]));
    }

    [Test]
    public async Task K11_Wenn_mi_nach_dem_Entfernen_Rueckgaengig_waehlt_dann_stehen_A_B_C_mit_derselben_Kennung_und_Haken_der_Fokus_liegt_auf_dem_Kaestchen_von_B_und_ein_Doppelklick_sendet_einmal()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, kennungen["B"], """{"erledigt":true}"""), 200, "B", true, 2);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(1000);

        await liste.WaehleEntfernenAsync("B");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.DoppelklickeRueckgaengigAsync();

        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.FokusIstAsync("kaestchen@B");
        Assert.That(await liste.ErledigtAsync(), Is.EqualTo(new[] { false, true, false }), "Haken wie vorher");
        Assert.That(liste.Wiederherstellkoerper(), Has.Count.EqualTo(1), "Doppelklick: genau eine Anfrage");
        var zeilen = await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung);
        Assert.That(zeilen.Split('~').Select(zeile => zeile.Split('|')[1]), Is.EqualTo(new[] { kennungen["A"], kennungen["B"], kennungen["C"] }), "dieselbe Kennung an derselben Stelle");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.KeinKnopfAsync("Rückgängig");
    }

    [Test]
    public async Task K11_Wenn_der_Server_auf_ein_Entfernen_mit_zwei_Eintraegen_antwortet_dann_heisst_der_Hinweis_2_Teilaufgaben_entfernt_und_Rueckgaengig_stellt_beide_wieder_her()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        var mi = await fall.MiAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0, speichereUndHalte: async (_, pfad, koerper) =>
        {
            // Der Server entfernt auf das Entfernen von B auch C (Antwort mit zwei Einträgen); Rückgängig läuft echt.
            if (pfad.EndsWith("/wiederherstellen", StringComparison.Ordinal))
            {
                var kennungenImKoerper = JsonDocument.Parse(koerper!).RootElement.GetProperty("teilaufgaben").EnumerateArray().Select(eintrag => eintrag.GetString()!).ToArray();
                var wiederhergestellt = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, kennungenImKoerper);
                return (wiederhergestellt.Status, wiederhergestellt.Inhalt);
            }

            var antwort = await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (kennungen["B"], 1), (kennungen["C"], 1));
            AufgabeLesen.DannSindEntfernt(antwort, "B", "C");
            return (antwort.Status, antwort.Inhalt);
        });

        await liste.WaehleEntfernenAsync("B");

        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        await liste.ZeigtZeilenAsync("A");
        await liste.KlickeRueckgaengigAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        Assert.That(liste.Wiederherstellkoerper(), Is.EqualTo(new[] { JsonSerializer.Serialize(new { teilaufgaben = new[] { kennungen["B"], kennungen["C"] } }) }));
        await liste.FokusIstAsync("kaestchen@B");
    }

    [TestCase(Teilaufgabenausgang.Konflikt, TestName = "K11_Rueckgaengig_abgewiesen_409")]
    [TestCase(Teilaufgabenausgang.TeilaufgabeWeg, TestName = "K11_Rueckgaengig_abgewiesen_404")]
    [TestCase(Teilaufgabenausgang.ZuViele, TestName = "K11_Rueckgaengig_abgewiesen_400")]
    public async Task K11_Wenn_Rueckgaengig_abgewiesen_wird_dann_bleibt_der_Hinweis_mit_dem_Alert_und_der_Fokus_am_Rueckgaengig(Teilaufgabenausgang ausgang)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "POST" ? ausgang : null));
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");

        await liste.KlickeRueckgaengigAsync();

        await liste.ZeigtAbweisungAsync(NichtWiederherstellbar);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.RueckgaengigIstFokussiertAsync();
        Assert.That(liste.Wiederherstellkoerper(), Has.Count.EqualTo(1));
        await liste.ZeigtZeilenAsync("A", "C");
    }

    [Test]
    public async Task K11_Wenn_die_Kennung_inzwischen_anderswo_vergeben_ist_dann_bleibt_der_Hinweis_mit_dem_Alert_und_das_Fenster_liest_nach()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        var mi = await fall.MiAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "Fremde Zeile", Guid.Parse(kennungen["B"])), 201, "Fremde Zeile", false, 1);

        await liste.KlickeRueckgaengigAsync();

        await liste.ZeigtAbweisungAsync(NichtWiederherstellbar);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.RueckgaengigIstFokussiertAsync();
        await liste.ZeigtZeilenAsync("A", "C");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Not.Contain(kennungen["B"]));
    }

    [Test]
    public async Task K11_F6_Wenn_Rueckgaengig_403_ergibt_dann_steht_der_Rechtshinweis_der_Hinweis_bleibt_und_die_Schreibaktionen_entfallen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "POST" ? Teilaufgabenausgang.RechtFehlt : null));
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");

        await liste.KlickeRueckgaengigAsync();

        await liste.ZeigtAbweisungAsync(OhneRecht);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.", null);
        await liste.AusblendschalterHatFokusAsync();
        await liste.EntfernenFehltImGanzenAbschnittAsync();
        await liste.HatKeineEingabeAsync();
    }

    [Test]
    public async Task K11_Wenn_Rueckgaengig_nicht_bestaetigt_wird_dann_haelt_die_Reihe_mit_Erneut_versuchen_am_Hinweis_und_die_Wiederholung_stellt_her()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        var versuche = 0;
        await liste.BeobachteAsync(0, (methode, _, _) =>
        {
            if (methode != "POST" || Interlocked.Increment(ref versuche) > 1)
            {
                return Task.FromResult<Teilaufgabenausgang?>(null);
            }

            return Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.Serverfehler);
        });
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");

        await liste.KlickeRueckgaengigAsync();

        await liste.ZeigtAbweisungAsync("Das Wiederherstellen konnte nicht bestätigt werden. Die Sendereihe ist angehalten.");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.ZeigtKnopfAsync("Erneut versuchen");
        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        Assert.That(liste.Wiederherstellkoerper(), Has.Count.EqualTo(2), "höchstens eine Wiederholung");
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1), "nie parallel");
    }

    [Test]
    public async Task K11_Wenn_Hinweis_schliessen_gewaehlt_wird_dann_gibt_es_kein_Rueckgaengig_mehr()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.BeobachteAsync(0);

        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.KlickeHinweisSchliessenAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();

        Assert.That(liste.Wiederherstellkoerper(), Is.Empty, "nach „Hinweis schließen“ gibt es kein Rückgängig mehr, es geht nichts hinaus");
        await liste.KeinKnopfAsync("Rückgängig");
    }

    [Test]
    public async Task K11_Wenn_die_Zeile_nach_dem_Entfernen_ausgeblendet_ist_dann_bleibt_der_Filter_an_und_Einblenden_hat_den_Fokus()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B");
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, kennungen["B"], """{"erledigt":true}"""), 200, "B", true, 2);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.BeobachteAsync(0);
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.SchalteAusblendenAsync();

        await liste.KlickeRueckgaengigAsync();

        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.AusblendenIstAsync(true);
        await liste.ZeigtZeilenAsync("A");
        await liste.ZaehlerZeigtAsync("1/2");
        await liste.ZeigtAusgeblendetAsync(1);
        await liste.FokusIstAsync("aufgabe-teilaufgaben-einblenden@");
    }

    [Test]
    public async Task K12_Wenn_der_Superadmin_B_vor_dem_Senden_abgehakt_hat_dann_wird_nichts_entfernt_B_steht_wieder_da_und_die_Meldung_nennt_es()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(2000);

        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtZeilenAsync("A", "C");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], """{"erledigt":true}"""), 200, "B", true, 2);
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtAbweisungAsync(Geaendert);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtHakenAsync("B");
        Assert.That(await liste.ErledigtAsync(), Is.EqualTo(new[] { false, true, false }), "der Stand des Servers");
        await liste.FokusIstAsync("griff@B");
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(1));
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|B|"));
    }

    [Test]
    public async Task K12_Wenn_der_Superadmin_B_vor_dem_Senden_entfernt_hat_dann_bleibt_B_fort_ohne_Hinweis_und_die_Meldung_nennt_es()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(2000);

        await liste.WaehleEntfernenAsync("B");
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"]), "B");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtAbweisungAsync(Geaendert);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.FokusLiegtImFeldAsync();
    }

    [Test]
    public async Task K12_Wenn_mi_vor_dem_Senden_das_Recht_verliert_dann_steht_B_wieder_da_mit_dem_Rechtshinweis_und_ohne_Schreibaktionen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "DELETE" ? Teilaufgabenausgang.RechtFehlt : null));

        await liste.WaehleEntfernenAsync("B");

        await liste.ZeigtAbweisungAsync(OhneRecht);
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.AusblendschalterHatFokusAsync();
        await liste.EntfernenFehltImGanzenAbschnittAsync();
    }

    [Test]
    public async Task K12_F7_Wenn_das_Entfernen_nicht_bestaetigt_wird_dann_haelt_die_Reihe_mit_Erneut_versuchen_an_B_und_die_Wiederholung_sendet_dasselbe_Entfernen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        var versuche = 0;
        await liste.BeobachteAsync(0, (methode, _, _) =>
        {
            if (methode != "DELETE" || Interlocked.Increment(ref versuche) > 1)
            {
                return Task.FromResult<Teilaufgabenausgang?>(null);
            }

            return Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.Serverfehler);
        });

        await liste.WaehleEntfernenAsync("B");

        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtMeldungAnZeileAsync("B", NichtBestaetigt);
        await liste.ZeigtKnopfAsync("Erneut versuchen");
        await liste.KeinKnopfAsync("Entfernen");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.FokusIstAsync("erneut@B");
        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(2));
        Assert.That(liste.Loeschanfragen().Distinct().Count(), Is.EqualTo(1), "dasselbe Entfernen");
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1), "nie parallel");
    }

    [Test]
    public async Task K12_F7_Wenn_die_erste_Anfrage_doch_ankam_dann_liest_das_Fenster_nach_und_meldet_dass_B_entfernt_ist_ohne_neuen_Hinweis()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        var mi = await fall.MiAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        var versuche = 0;
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode != "DELETE" || Interlocked.Increment(ref versuche) > 1)
            {
                return null;
            }

            AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, kennungen["B"], 1), "B");
            return Teilaufgabenausgang.Abbruch;
        });
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtMeldungAnZeileAsync("B", NichtBestaetigt);

        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtAbweisungAsync(SchonEntfernt);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "C");
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(2));
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1));
    }

    [Test]
    public async Task K12_Wenn_mi_beim_Warten_im_Feld_tippt_dann_nimmt_die_Meldung_den_Fokus_nicht_und_der_Text_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(1500, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "DELETE" ? Teilaufgabenausgang.Serverfehler : null));

        await liste.WaehleEntfernenAsync("B");
        await liste.SchreibeAsync("Hallo");
        await liste.ZeigtMeldungAnZeileAsync("B", NichtBestaetigt);

        await liste.FokusLiegtImFeldAsync();
        Assert.That(await liste.FeldwertAsync(), Is.EqualTo("Hallo"));
        await liste.ZeigtKnopfAsync("Erneut versuchen");
    }

    [Test]
    public async Task K12_Wenn_eine_Zeile_noch_ausstehend_ist_dann_laesst_sie_sich_entfernen_und_das_Entfernen_geht_nach_ihrer_Anlage_mit_Stand_1()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtLeerzustandAsync();
        await liste.BeobachteAsync(1500);

        await liste.LegeAnAsync("B");
        await liste.ZeigtZeilenAsync("B");
        await liste.WaehleEntfernenAsync("B");

        await liste.ZeigtAnzahlAsync(0);
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        Assert.That(liste.Anlegeanfragen(), Has.Count.EqualTo(1));
        var loeschen = liste.Loeschanfragen();
        Assert.That(loeschen, Has.Count.EqualTo(1));
        Assert.That(loeschen[0], Does.EndWith("?version=1"));
        Assert.That(liste.Schreibadressen()[0], Does.StartWith("POST "), "erst die Anlage, dann das Entfernen");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Is.Empty);
    }

    [Test]
    public async Task K12_Wenn_mi_B_abhakt_und_sofort_entfernt_dann_sendet_das_Entfernen_den_Stand_nach_dem_Haken()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(800);

        await liste.KlickeKaestchenAsync("B");
        await liste.WaehleEntfernenAsync("B");

        await liste.ZeigtZeilenAsync("A", "C");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        Assert.That(liste.Loeschanfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen["B"]}?version=2" }));
        Assert.That(liste.Schreibadressen()[0], Does.StartWith("PATCH "), "erst der Haken");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Not.Contain("|B|"));
    }

    [Test]
    public async Task K12_F8_Wenn_Entfernen_doppelt_geklickt_oder_die_Taste_gehalten_wird_dann_geht_hoechstens_eine_Anfrage_hinaus_und_nichts_wird_angelegt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C", "D");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(1000);

        await liste.OeffneDasZeilenmenueAsync("B");
        await liste.ZeileMit("B").Locator(".teilaufgaben-entfernen").ClickAsync(new() { ClickCount = 2 });
        await liste.ZeigtZeilenAsync("A", "C", "D");
        await WarteBisAsync(() => liste.Abgeschlossen >= 1);

        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(1), "Doppelklick: genau eine Anfrage");
        Assert.That(liste.Schreibadressen(), Has.Count.EqualTo(1), "der zweite Klick löst nichts anderes aus");
        await liste.KeinEditorAsync();

        await liste.FuelleDasFeldOhneFokusAsync("Neu");
        await liste.FokussiereGriffAsync("C");
        await liste.DrueckeAsync("Enter");
        await liste.DrueckeAsync("ArrowDown");
        await liste.DrueckeAsync("ArrowDown");
        await liste.DrueckeAsync("ArrowDown");
        await liste.HalteTasteGedruecktAsync("Enter", 4);

        await liste.ZeigtZeilenAsync("A", "D");
        await WarteBisAsync(() => liste.Abgeschlossen >= 2);
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(2), "gehaltene Taste: ein Entfernen");
        Assert.That(liste.Anlegeanfragen(), Is.Empty, "die gehaltene Taste legt im Feld nichts an");
    }

    [Test]
    public async Task K13_Wenn_mi_B_entfernt_und_rueckgaengig_macht_dann_sieht_der_Superadmin_beides_ohne_Neuladen_ohne_Hinweis_und_sein_Entwurf_an_A_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var mi = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        await using var superadmin = await fall.GegebenDerSuperadminImFensterAsync(fall.Rechnung);
        var eigene = mi.Teilaufgaben;
        var fremde = superadmin.Teilaufgaben;
        await eigene.ZeigtZeilenAsync("A", "B", "C");
        await fremde.ZeigtZeilenAsync("A", "B", "C");
        await fremde.InstalliereMessungAsync();
        await superadmin.NeuLadenAsync();
        await fremde.ZeigtZeilenAsync("A", "B", "C");
        await superadmin.Beschreibung.WarteBisDerStromOffenIstAsync();
        await fremde.KlickeStiftAsync("A");
        await fremde.SchreibeInsEditorfeldAsync("Mein halber Gedanke");
        await eigene.BeobachteAsync(0);

        await eigene.WaehleEntfernenAsync("B");
        await eigene.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await fremde.WarteBisDieFremdeAenderungGelesenIstAsync(1);

        await fremde.ZeigtZeilenAsync("A", "C");
        await fremde.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(await fremde.EditorwertAsync(), Is.EqualTo("Mein halber Gedanke"), "der Entwurf bleibt Zeichen für Zeichen");

        await eigene.KlickeRueckgaengigAsync();
        await eigene.ZeigtKeinenEntferntHinweisAsync();
        await fremde.WarteBisDieFremdeAenderungGelesenIstAsync(2);

        await fremde.ZeigtZeilenAsync("A", "B", "C");
        await fremde.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(await fremde.EditorwertAsync(), Is.EqualTo("Mein halber Gedanke"));
        Assert.That((await fremde.MessungAsync()).Strommeldungen, Is.EqualTo(2), "je Handlung genau eine Meldung");
        Assert.That(fremde.Schreibadressen(), Is.Empty);
    }

    [Test]
    public async Task K13_F5_Wenn_der_Superadmin_einen_Entwurf_an_B_hat_und_mi_B_entfernt_dann_bleibt_der_Entwurf_mit_Meldung_und_Verwerfen_und_Speichern_ist_nicht_moeglich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var mi = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        await using var superadmin = await fall.GegebenDerSuperadminImFensterAsync(fall.Rechnung);
        var eigene = mi.Teilaufgaben;
        var fremde = superadmin.Teilaufgaben;
        await eigene.ZeigtZeilenAsync("A", "B", "C");
        await fremde.ZeigtZeilenAsync("A", "B", "C");
        await fremde.BeobachteAsync(0);
        await superadmin.Beschreibung.WarteBisDerStromOffenIstAsync();
        await fremde.KlickeStiftAsync("B");
        await fremde.SchreibeInsEditorfeldAsync("Rückmeldung mit dem Team abstimmen.");

        await eigene.WaehleEntfernenAsync("B");
        await eigene.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");

        await fremde.ZeigtMeldungAsync(FremdEntfernt);
        await fremde.ZeigtZaehlerlosenEntwurfAsync("Rückmeldung mit dem Team abstimmen.");
        await fremde.ZaehlerZeigtAsync("0/2");
        await fremde.KeinSpeichernAmEntwurfAsync();
        await fremde.ZeigtKnopfAsync("Verwerfen");
        await fremde.ZeigtKeinenEntferntHinweisAsync();
        await fremde.Editorfeld.PressAsync("Enter");
        Assert.That(fremde.Schreibadressen(), Is.Empty, "kein PATCH, der 404 liefert und den Entwurf verwirft");
        await fremde.ZeigtMeldungAsync(FremdEntfernt);
        await fremde.KlickeAsync("Verwerfen");
        await fremde.KeinEditorAsync();
        await fremde.ZeigtZeilenAsync("A", "C");
        await fremde.ZaehlerZeigtAsync("0/2");
    }

    [Test]
    public async Task K13_Wenn_die_fokussierte_Zeile_fremd_entfernt_wird_dann_wandert_der_Fokus_auf_die_naechste_sonst_die_vorige_sonst_ins_Feld_ohne_Ansage()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var superadmin = await fall.GegebenDerSuperadminImFensterAsync(fall.Rechnung);
        var fremde = superadmin.Teilaufgaben;
        await fremde.ZeigtZeilenAsync("A", "B", "C");
        await fremde.BeobachteAsync(0);
        await superadmin.Beschreibung.WarteBisDerStromOffenIstAsync();

        await fremde.FokussiereKaestchenAsync("B");
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(await fall.MiAsync(), fall.Rechnung, kennungen["B"]), "B");
        await fremde.ZeigtZeilenAsync("A", "C");
        await fremde.FokusIstAsync("kaestchen@C");

        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(await fall.MiAsync(), fall.Rechnung, kennungen["C"]), "C");
        await fremde.ZeigtZeilenAsync("A");
        await fremde.FokusIstAsync("kaestchen@A");

        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(await fall.MiAsync(), fall.Rechnung, kennungen["A"]), "A");
        await fremde.ZeigtAnzahlAsync(0);
        await fremde.FokusLiegtImFeldAsync();
        await fremde.ZeigtAnsageAsync("");
        await fremde.ZeigtKeinenEntferntHinweisAsync();
    }

    // Nacharbeit 1 (Code-Review #242, Muss 1): Entfernen darf „Erneut versuchen“ einer früheren Aktion nicht verstecken. Die frühere Anfrage wird von einem Halter
    // gehalten (Bedingung statt Pause) und erst nach dem Entfernen mit dem Fehlausgang beantwortet.
    [TestCase(false, Teilaufgabenausgang.Serverfehler, TestName = "N1_Haken_offen_dann_B_entfernt_dann_5xx_zeigt_Erneut_versuchen")]
    [TestCase(true, Teilaufgabenausgang.Serverfehler, TestName = "N1_Anlage_offen_dann_B_entfernt_dann_5xx_zeigt_Erneut_versuchen")]
    [TestCase(false, Teilaufgabenausgang.Abbruch, TestName = "N1_Haken_offen_dann_B_entfernt_dann_Netzabbruch_zeigt_Erneut_versuchen")]
    [TestCase(true, Teilaufgabenausgang.Abbruch, TestName = "N1_Anlage_offen_dann_B_entfernt_dann_Netzabbruch_zeigt_Erneut_versuchen")]
    public async Task N1_Wenn_B_entfernt_wird_waehrend_ihre_fruehere_Aktion_offen_ist_und_diese_scheitert_dann_bestaetigt_Erneut_versuchen_sie_zuerst_und_entfernt_dann_B(bool anlage, Teilaufgabenausgang ausgang)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "C");
        if (!anlage)
        {
            kennungen = await LegeAnAsync(fall, "B");
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync(anlage ? new[] { "A", "C" } : new[] { "A", "C", "B" });
        var gehalten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var schreibende = 0;
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode == "GET" || Interlocked.Increment(ref schreibende) > 1)
            {
                return null;
            }

            gehalten.TrySetResult();
            await freigabe.Task;
            return ausgang;
        });

        if (anlage)
        {
            await liste.LegeAnAsync("B");
        }
        else
        {
            await liste.KlickeKaestchenAsync("B");
        }

        await gehalten.Task;
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtZeilenAsync("A", "C");
        freigabe.SetResult();

        await liste.ZeigtMeldungAnZeileAsync("B", Unbestaetigt);
        await liste.ZeigtKnopfAsync("Erneut versuchen");
        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.ZeigtKeineAbweisungAsync();
        var loeschanfragen = liste.Loeschanfragen();
        Assert.That(loeschanfragen, Has.Count.EqualTo(1), "erst die frühere Aktion, dann ein Entfernen");
        Assert.That(loeschanfragen[0], Does.StartWith($"DELETE /api/aufgaben/{fall.Rechnung}/teilaufgaben/").And.EndWith(anlage ? "?version=1" : $"{kennungen["B"]}?version=2"),
            "das Entfernen trägt den bestätigten Stand");
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1), "nie parallel");

        await liste.LegeAnAsync("D");
        await liste.ZeigtZeilenAsync("A", "C", "D");
        await WarteAufZeilenAsync(fall, zeilen => zeilen.Contains("|D|") && !zeilen.Contains("|B|"));
    }

    // Auch eine bereits sichtbare Meldung mit „Erneut versuchen“ bleibt, wenn genau diese Zeile entfernt wird.
    [Test]
    public async Task N1_Wenn_an_B_schon_Erneut_versuchen_steht_und_B_entfernt_wird_dann_bleibt_der_Knopf_und_die_Wiederholung_entfernt_B()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        var schreibende = 0;
        await liste.BeobachteAsync(0, (methode, _, _) =>
            Task.FromResult<Teilaufgabenausgang?>(methode != "GET" && Interlocked.Increment(ref schreibende) == 1 ? Teilaufgabenausgang.Serverfehler : null));
        await liste.KlickeKaestchenAsync("B");
        await liste.ZeigtMeldungAnZeileAsync("B", Unbestaetigt);
        await liste.ZeigtKnopfAsync("Erneut versuchen");

        await liste.WaehleEntfernenAsync("B");

        await liste.ZeigtMeldungAnZeileAsync("B", Unbestaetigt);
        await liste.ZeigtKnopfAsync("Erneut versuchen");
        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        Assert.That(liste.Loeschanfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen["B"]}?version=2" }));
        await liste.LegeAnAsync("D");
        await liste.ZeigtZeilenAsync("A", "C", "D");
        await WarteAufZeilenAsync(fall, zeilen => zeilen.Contains("|D|") && !zeilen.Contains("|B|"));
    }

    // Nacharbeit 1 (Muss 2): ein neuer Hinweis (C entfernt) darf „Erneut versuchen“ des alten Rückgängig (B) nicht verstecken; die Meldung steht am sichtbaren Hinweis.
    [TestCase(Teilaufgabenausgang.Serverfehler, TestName = "N1_Rueckgaengig_B_bei_Entfernen_C_dann_5xx_zeigt_Erneut_versuchen")]
    [TestCase(Teilaufgabenausgang.Abbruch, TestName = "N1_Rueckgaengig_B_bei_Entfernen_C_dann_Netzabbruch_zeigt_Erneut_versuchen")]
    public async Task N2_Wenn_Rueckgaengig_B_gewaehlt_und_C_bestaetigt_wird_und_die_Wiederherstellung_scheitert_dann_holt_Erneut_versuchen_nur_B_zurueck(Teilaufgabenausgang ausgang)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        var gehalten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loeschen = 0;
        var wiederherstellen = 0;
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode == "DELETE" && Interlocked.Increment(ref loeschen) == 2)
            {
                gehalten.TrySetResult();
                await freigabe.Task;
                return null;
            }

            return methode == "POST" && Interlocked.Increment(ref wiederherstellen) == 1 ? ausgang : null;
        });
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.WaehleEntfernenAsync("C");
        await gehalten.Task;
        await liste.KlickeRueckgaengigAsync();
        freigabe.SetResult();

        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „C“ entfernt.");
        await liste.ZeigtAbweisungAsync("Das Wiederherstellen konnte nicht bestätigt werden. Die Sendereihe ist angehalten.");
        await liste.ZeigtKnopfAsync("Erneut versuchen");
        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtZeilenAsync("A", "B");
        await liste.ZeigtKeineAbweisungAsync();
        Assert.That(liste.Wiederherstellkoerper(), Has.Count.EqualTo(2), "genau eine Wiederholung");
        Assert.That(liste.Wiederherstellkoerper().Distinct().Count(), Is.EqualTo(1), "dasselbe Wiederherstellen, nur B");
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1), "nie parallel");
        await liste.LegeAnAsync("D");
        await liste.ZeigtZeilenAsync("A", "B", "D");
        await WarteAufZeilenAsync(fall, zeilen => zeilen.Contains("|D|") && zeilen.Contains("|B|") && !zeilen.Contains("|C|"));
    }

    // Dieselbe Klasse bei einer Abweisung: auch der Grund des abgewiesenen Rückgängig steht am sichtbaren (neuen) Hinweis.
    [Test]
    public async Task N2_Wenn_Rueckgaengig_B_abgewiesen_wird_nachdem_der_Hinweis_C_ihn_ersetzt_hat_dann_steht_der_Grund_am_sichtbaren_Hinweis()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        var gehalten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loeschen = 0;
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode == "DELETE" && Interlocked.Increment(ref loeschen) == 2)
            {
                gehalten.TrySetResult();
                await freigabe.Task;
                return null;
            }

            return methode == "POST" ? Teilaufgabenausgang.Konflikt : null;
        });
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.WaehleEntfernenAsync("C");
        await gehalten.Task;
        await liste.KlickeRueckgaengigAsync();
        freigabe.SetResult();

        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „C“ entfernt.");
        await liste.ZeigtAbweisungAsync(NichtWiederherstellbar);
    }

    private static async Task WarteAufZeilenAsync(AufgabeLesen fall, Func<string, bool> bedingung)
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < frist)
        {
            if (bedingung(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)))
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("Der erwartete Bestand trat nicht innerhalb von 30 Sekunden ein: " + await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung));
    }

    private static async Task<Dictionary<string, string>> LegeAnAsync(AufgabeLesen fall, params string[] texte)
    {
        var mi = await fall.MiAsync();
        var kennungen = new Dictionary<string, string>();
        foreach (var text in texte)
        {
            var antwort = await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, text);
            kennungen[text] = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, text, false, 1));
        }

        return kennungen;
    }

    private static async Task WarteBisAsync(Func<bool> bedingung)
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < frist)
        {
            if (bedingung())
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("Die erwartete Bedingung trat nicht innerhalb von 30 Sekunden ein.");
    }
}
