using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00087 K4–K9 im Browser (I0228 F0027, B0848–B0852): „Erledigte entfernen (n)“ im Aufgabenfenster. Browser-Eigenes (Knopf, Zahl, Fokus, Ansage, Sperre,
// zweite Sitzung); die Wege am Server sind in F0031 geprüft (`TeilaufgabenEntfernenUeberDieApiTests`, K6–K8). Zeilen der Angriffsmatrix I0198, Abschnitt
// „Sammelknopf“ (Sa1–Sa11), im Namen. Wortlaute stehen wörtlich im Test (Artboard D0011 #teilaufgaben-sammeln-*, PO #233 vom 2026-12-05 und 2026-12-07).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabenSammelnImBrowserTests
{
    private const string Geaendert = "Die Teilaufgaben wurden inzwischen geändert. Es wurde nichts entfernt.";
    private const string SchonEntfernt = "Die Teilaufgaben wurden inzwischen entfernt.";
    private const string NichtBestaetigt = "Das Entfernen konnte nicht bestätigt werden. Die Sendereihe ist angehalten.";
    private const string OhneRecht = "Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.";
    private const string Ungueltig = "Die Anfrage war ungültig. Bitte versuche es erneut.";

    // Sa-K, R00087 K4: eine Anfrage mit Kennungen und Ständen aus dem Modell, sofort fort, Hinweis, Fokus im Feld, „Rückgängig“ mit einer weiteren Anfrage.
    [Test]
    public async Task K4_Sa_K_Wenn_mi_Erledigte_entfernen_2_waehlt_dann_geht_genau_eine_Anfrage_mit_den_Kennungen_und_Staenden_hinaus_und_Rueckgaengig_stellt_alle_vier_wieder_her()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.SammelknopfZeigtAsync(2);
        liste.ZaehleBrowserdialoge();
        await liste.BeobachteAsync(2000);

        await liste.KlickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A", "D");
        await liste.FokusLiegtImFeldAsync();
        await liste.SammelknopfFehltAsync();
        await liste.KeineRueckfrageAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        await liste.FokusLiegtImFeldAsync();
        await liste.HinweisHatKeinenFokusAsync();
        Assert.That(liste.Mengenkoerper(), Is.EqualTo(new[] { Koerper(("B", kennungen, 2), ("C", kennungen, 2)) }), "Sa1 a: Kennungen aus dem Modell, Stand beim Senden, keine Pauschalform");
        Assert.That(liste.Sammeladressen(), Has.Count.EqualTo(1), "genau eine Anfrage, kein DELETE");
        Assert.That(liste.Schreibadressen(), Has.Count.EqualTo(1));
        Assert.That(liste.Browserdialoge, Is.Zero);
        var bestand = await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung);
        Assert.That(bestand, Does.Not.Contain("|B|").And.Not.Contain("|C|").And.Contain("|A|").And.Contain("|D|"));
        var historie = await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung);
        Assert.That(Regex.Matches(historie, "teilaufgabe\\.entfernt\\|").Count, Is.EqualTo(2), "je Entfernte eine Historienzeile");

        await liste.DoppelklickeRueckgaengigAsync();

        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        Assert.That(liste.Wiederherstellkoerper(), Is.EqualTo(new[] { JsonSerializer.Serialize(new { teilaufgaben = new[] { kennungen["B"], kennungen["C"] } }) }),
            "genau eine weitere Anfrage, Kennungen aus dem Hinweis");
        await liste.FokusIstAsync("kaestchen@B");
        await liste.SammelknopfZeigtAsync(2);
        Assert.That(Regex.Matches(await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung), "teilaufgabe\\.wiederhergestellt\\|").Count, Is.EqualTo(2));
    }

    // B0848: die Zahl und der Name, auch bei aktivem Ausblenden; die Menge zählt die ausgeblendeten mit; ohne Erledigte und für `jb` gibt es den Knopf nicht.
    [Test]
    public async Task K4_B0848_Wenn_Zeilen_abgehakt_und_wieder_geoeffnet_werden_dann_traegt_der_Knopf_die_Zahl_auch_bei_aktivem_Ausblenden_und_fehlt_ohne_Erledigte()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.SammelknopfZeigtAsync(2);

        await liste.KlickeKaestchenAsync("D");
        await liste.SammelknopfZeigtAsync(3);
        await liste.KlickeKaestchenAsync("D");
        await liste.SammelknopfZeigtAsync(2);

        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A", "D");
        await liste.ZeigtAusgeblendetAsync(2);
        await liste.SammelknopfZeigtAsync(2);
        await liste.KlickeKaestchenAsync("A");
        await liste.ZeigtZeilenAsync("D");
        await liste.SammelknopfZeigtAsync(3);
        await liste.KlickeKaestchenAsync("D");
        await liste.ZeigtZeilenAsync();
        await liste.SammelknopfZeigtAsync(4);

        await liste.BlendeEinAsync();
        await liste.KlickeKaestchenAsync("A");
        await liste.KlickeKaestchenAsync("D");
        await liste.KlickeKaestchenAsync("B");
        await liste.KlickeKaestchenAsync("C");
        await liste.SammelknopfFehltAsync();
    }

    [Test]
    public async Task K4_Sa8_Wenn_jb_eingeladen_ist_dann_gibt_es_den_Sammelknopf_nicht_im_DOM_auch_bei_aktivem_Ausblenden_und_mi_hat_ihn()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C"], ["B", "C"]);
        await using (var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board"))
        {
            await jb.Teilaufgaben.ZeigtZeilenAsync("A", "B", "C");
            await jb.Teilaufgaben.SammelknopfFehltAsync();
            await jb.Teilaufgaben.EntfernenFehltImGanzenAbschnittAsync();
            await jb.Teilaufgaben.SchalteAusblendenAsync();
            await jb.Teilaufgaben.ZeigtAusgeblendetAsync(2);
            await jb.Teilaufgaben.SammelknopfFehltAsync();
            Assert.That(await jb.Teilaufgaben.PruefeImAbschnittAsync<bool>("a => a.querySelector('.teilaufgaben-sammeln, #aufgabe-teilaufgaben-sammeln, [hidden] button') === null"),
                Is.True, "kein Sammelknopf, auch kein verstecktes Gegenstück");
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        await seite.Teilaufgaben.ZeigtZeilenAsync("A", "B", "C");
        await seite.Teilaufgaben.SammelknopfZeigtAsync(2);
    }

    // Sa8 und Sa5: das Recht geht verloren, der Server weist mit 403 ab: alle Zeilen zurück, Rechtshinweis, Fokus am Schalter, kein Knopf mehr.
    [Test]
    public async Task K4_Sa5_Sa8_Wenn_der_Server_mit_403_abweist_dann_stehen_alle_Zeilen_wieder_da_mit_dem_Rechtshinweis_ohne_Knopf_und_der_Fokus_liegt_am_Schalter()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "POST" ? Teilaufgabenausgang.RechtFehlt : null));

        await liste.KlickeSammelnAsync();

        await liste.ZeigtAbweisungAsync(OhneRecht);
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.AusblendschalterHatFokusAsync();
        await liste.SammelknopfFehltAsync();
        await liste.EntfernenFehltImGanzenAbschnittAsync();
    }

    [Test]
    public async Task K4_Sa5_Wenn_der_Server_den_Mengenweg_mit_400_abweist_dann_stehen_alle_Zeilen_wieder_da_und_die_Anfrage_war_ungueltig_wird_gemeldet()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "POST" ? Teilaufgabenausgang.ZuViele : null));

        await liste.KlickeSammelnAsync();

        await liste.ZeigtAbweisungAsync(Ungueltig);
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.SammelknopfZeigtAsync(2);
        await liste.SammelknopfHatFokusAsync();
    }

    // Sa1 b, R00087 K5: eine zweite Sitzung öffnet B wieder, bevor die Anfrage den Server erreicht: 409, nichts entfernt, alle Zeilen zurück, Meldung in der Mehrzahl,
    // nachgelesener Stand, Knopf mit der neuen Zahl, Fokus am Sammelknopf; ein erneuter Druck entfernt genau C. Die Lesungen sind angehalten: dass alle Zeilen
    // der Menge zurückkehren, darf nicht erst das Nachlesen besorgen (Mutant „nur die erste Zeile zurück“).
    [Test]
    public async Task K5_Sa1_Sa5_Wenn_B_vor_dem_Senden_wieder_geoeffnet_wurde_dann_wird_nichts_entfernt_alle_Zeilen_stehen_wieder_da_und_ein_erneuter_Druck_entfernt_genau_C()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(2000);
        var lesungen = await liste.HalteDieLesungenAnAsync(fall.Rechnung);

        await liste.KlickeSammelnAsync();
        await liste.ZeigtZeilenAsync("A", "D");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], """{"erledigt":false}"""), 200, "B", false, 3);
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.ZeigtAbweisungAsync(Geaendert);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.SammelknopfHatFokusAsync();
        lesungen.LasseAbJetztDurch();
        await Assert.ThatAsync(async () => await liste.ErledigtAsync(), Is.EqualTo(new[] { false, false, true, false }).After(10000, 50), "der nachgelesene Stand des Servers");
        await liste.SammelknopfZeigtAsync(1);
        await liste.SammelknopfHatFokusAsync();
        var bestand = await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung);
        Assert.That(bestand, Does.Contain("|A|").And.Contain("|B|").And.Contain("|C|").And.Contain("|D|"));
        Assert.That(await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung), Does.Not.Contain("teilaufgabe.entfernt"), "keine Historienzeile");

        await liste.KlickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A", "B", "D");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „C“ entfernt.");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(1), "eine Kennung ist ein DELETE mit dem Stand des Servers");
        Assert.That(liste.Loeschanfragen()[0], Does.EndWith($"/teilaufgaben/{kennungen["C"]}?version=2"));
        Assert.That(liste.Mengenkoerper(), Has.Count.EqualTo(1), "nur die erste Anfrage ging an den Mengenweg");
    }

    [Test]
    public async Task K5_Sa5_Wenn_C_vor_dem_Senden_von_einer_zweiten_Sitzung_entfernt_wurde_dann_wird_nichts_entfernt_B_steht_wieder_da_und_die_Meldung_nennt_es()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(2000);

        await liste.KlickeSammelnAsync();
        await liste.ZeigtZeilenAsync("A", "D");
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["C"], 2), "C");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtZeilenAsync("A", "B", "D");
        await liste.ZeigtAbweisungAsync(Geaendert);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.SammelknopfZeigtAsync(1);
        await liste.SammelknopfHatFokusAsync();
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|B|"), "B wurde nicht entfernt: alles oder nichts");
    }

    // Sa1 c: eine neue erledigte Teilaufgabe „E“ einer zweiten Sitzung war nie im Fenster beim Druck, sie bleibt und steht nicht im Körper.
    [Test]
    public async Task Sa1_Wenn_eine_zweite_Sitzung_eine_neue_erledigte_Teilaufgabe_anlegt_dann_bleibt_sie_stehen_und_steht_nicht_im_Koerper()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(2000);

        await liste.KlickeSammelnAsync();
        var angelegt = await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Rechnung, "E");
        var e = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(angelegt, 201, "E", false, 1));
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, e, """{"erledigt":true}"""), 200, "E", true, 2);
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        await liste.ZeigtZeilenAsync("A", "D", "E");
        await liste.SammelknopfZeigtAsync(1);
        Assert.That(liste.Mengenkoerper(), Is.EqualTo(new[] { Koerper(("B", kennungen, 2), ("C", kennungen, 2)) }));
    }

    // Sa1 d: ein Haken, der beim Druck noch aussteht, geht vor dem Entfernen an den Server; Menge und Stand tragen ihn.
    [Test]
    public async Task K5_Sa1_Sa9_Wenn_ein_Haken_beim_Druck_noch_aussteht_dann_geht_er_vor_dem_Entfernen_hinaus_und_Menge_und_Stand_tragen_ihn()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(1500);

        await liste.KlickeKaestchenAsync("D");
        await liste.SammelknopfZeigtAsync(3);
        await liste.KlickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtEntferntHinweisAsync("3 Teilaufgaben entfernt.");
        Assert.That(liste.Schreibadressen().Select(adresse => adresse.Split(' ')[0]).ToArray(), Is.EqualTo(new[] { "PATCH", "POST" }), "erst der Haken, dann das Entfernen");
        Assert.That(liste.Mengenkoerper(), Is.EqualTo(new[] { Koerper(("B", kennungen, 2), ("C", kennungen, 2), ("D", kennungen, 2)) }), "Zahl im Knopf = Zahl der Kennungen im Körper, D mit seinem neuen Stand");
    }

    // Sa2, PO 2026-12-07: eine erledigte Zeile mit eigenem offenem Entwurf gehört weder zur Menge noch zur Zahl; endet der Entwurf, zählt sie wieder.
    [Test]
    public async Task Sa2_Wenn_an_einer_erledigten_Zeile_ein_Entwurf_offen_ist_dann_steht_sie_nicht_in_Menge_und_Zahl_und_der_Entwurf_bleibt_Zeichen_fuer_Zeichen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(0);
        await liste.KlickeStiftAsync("B");
        await liste.SchreibeInsEditorfeldAsync("B mit halbem Gedanken");
        await liste.SammelknopfZeigtAsync(1);

        await liste.KlickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A", "B", "D");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „C“ entfernt.");
        Assert.That(await liste.EditorwertAsync(), Is.EqualTo("B mit halbem Gedanken"), "der Entwurf bleibt Zeichen für Zeichen");
        Assert.That(liste.Sammeladressen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen["C"]}?version=2" }), "die Kennung der Entwurfszeile fehlt in der Anfrage");
        await liste.SammelknopfFehltAsync();

        await liste.Editorfeld.FocusAsync();
        await liste.DrueckeAsync("Escape");
        await liste.KeinEditorAsync();
        await liste.SammelknopfZeigtAsync(1);
    }

    // Sa3: Doppelklick und gehaltene Taste senden genau einmal; ohne Zeilen gibt es den Knopf nicht, also auch keine leere Liste.
    [Test]
    public async Task Sa3_Wenn_der_Sammelknopf_doppelt_geklickt_oder_die_Taste_gehalten_wird_dann_geht_genau_eine_Anfrage_hinaus_und_nichts_wird_angelegt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C", "D", "E", "F"], ["B", "C", "E", "F"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D", "E", "F");
        await liste.BeobachteAsync(1000);

        await liste.DoppelklickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A", "D");
        await WarteBisAsync(() => liste.Abgeschlossen >= 1);
        Assert.That(liste.Schreibadressen(), Has.Count.EqualTo(1), "Doppelklick: genau eine Anfrage, der zweite Klick löst nichts aus");
        Assert.That(liste.Mengenkoerper(), Has.Count.EqualTo(1));
        await liste.SammelknopfFehltAsync();
        await liste.KeinEditorAsync();

        await liste.KlickeKaestchenAsync("A");
        await liste.KlickeKaestchenAsync("D");
        await liste.SammelknopfZeigtAsync(2);
        await liste.FuelleDasFeldOhneFokusAsync("Neu");
        await liste.FokussiereSammelknopfAsync();
        await liste.HalteTasteGedruecktAsync("Enter", 30);

        await liste.ZeigtZeilenAsync();
        await WarteBisAsync(() => liste.Abgeschlossen >= 4);
        Assert.That(liste.Mengenkoerper(), Has.Count.EqualTo(2), "gehaltene Taste: ein Entfernen");
        Assert.That(liste.Anlegeanfragen().Where(adresse => !adresse.EndsWith("/entfernen", StringComparison.Ordinal)), Is.Empty, "die gehaltene Taste legt im Feld nichts an");
        await liste.SammelknopfFehltAsync();
    }

    // Sa3 auf dem schmalen Schirm: bricht der Knopf unter den Schalter um, rückt sein Verschwinden die Liste nach oben, und der zweite Klick eines Doppelklicks
    // träfe die Zeile darunter (öffnet ihren Editor); der Klickschutz des Abschnitts verbraucht ihn.
    [Test]
    public async Task Sa3_Wenn_auf_dem_schmalen_Schirm_doppelt_geklickt_wird_dann_trifft_der_zweite_Klick_keine_Zeile_darunter()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SetzeSchirmbreiteAsync(360);
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.SammelknopfZeigtAsync(2);
        await liste.BeobachteAsync(1000);

        await liste.DoppelklickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A", "D");
        await WarteBisAsync(() => liste.Abgeschlossen >= 1);
        await liste.KeinEditorAsync();
        Assert.That(liste.Schreibadressen(), Has.Count.EqualTo(1), "genau eine Anfrage, der zweite Klick löst nichts aus");
        await liste.FokusLiegtImFeldAsync();
    }

    // B0850 (Hinweis und „Rückgängig“ gebaut mit #242, hier über den Sammelweg nachgewiesen): ein Sammelentfernen ersetzt einen Einzelhinweis und ein Einzelentfernen den
    // Sammelhinweis; es steht immer genau ein Hinweis.
    [Test]
    public async Task K4_B0850_Wenn_Einzel_und_Sammelentfernen_aufeinander_folgen_dann_ersetzt_jedes_den_Hinweis_des_anderen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C", "D", "E"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D", "E");
        await liste.BeobachteAsync(0);

        await liste.WaehleEntfernenAsync("A");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „A“ entfernt.");
        await liste.KlickeSammelnAsync();
        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        Assert.That(await liste.AnzahlEntferntHinweiseAsync(), Is.EqualTo(1), "das Sammelentfernen ersetzt den Einzelhinweis");
        await liste.FokusLiegtImFeldAsync();

        await liste.WaehleEntfernenAsync("D");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „D“ entfernt.");
        Assert.That(await liste.AnzahlEntferntHinweiseAsync(), Is.EqualTo(1), "das Einzelentfernen ersetzt den Sammelhinweis");
        await liste.ZeigtZeilenAsync("E");
    }

    // B0850: „Rückgängig“ nach dem Sammelentfernen bei aktivem Ausblenden: der Filter bleibt, die erledigten bleiben verborgen, der Fokus liegt auf „Einblenden“.
    [Test]
    public async Task K4_B0850_Wenn_nach_dem_Sammelentfernen_bei_aktivem_Ausblenden_Rueckgaengig_gewaehlt_wird_dann_bleibt_der_Filter_an_und_Einblenden_hat_den_Fokus()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SchalteAusblendenAsync();
        await liste.ZeigtZeilenAsync("A", "D");
        await liste.SammelknopfZeigtAsync(2);
        await liste.BeobachteAsync(0);

        await liste.KlickeSammelnAsync();
        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        await liste.ZeigtAusgeblendetAsync(0);
        await liste.KlickeRueckgaengigAsync();

        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.AusblendenIstAsync(true);
        await liste.ZeigtZeilenAsync("A", "D");
        await liste.ZeigtAusgeblendetAsync(2);
        await liste.FokusIstAsync("aufgabe-teilaufgaben-einblenden@");
        await liste.SammelknopfZeigtAsync(2);
    }

    // B0849: solange eine Sammelaktion in der Reihe steht, ist der Knopf gesperrt (aber fokussierbar); ein Druck sendet nichts, danach geht er wieder.
    [Test]
    public async Task K4_B0849_Wenn_waehrend_des_Sendens_eine_weitere_Zeile_erledigt_wird_dann_ist_der_Knopf_gesperrt_und_ein_Druck_sendet_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(1500);

        await liste.KlickeSammelnAsync();
        await liste.KlickeKaestchenAsync("D");
        await liste.SammelknopfZeigtAsync(1);
        await liste.SammelknopfIstGesperrtAsync(true);
        await liste.KlickeGesperrtenSammelknopfAsync();

        await liste.ZeigtZeilenAsync("A", "D");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.LasseDieSeiteLeerlaufenAsync();
        Assert.That(liste.Schreibadressen(), Has.Count.EqualTo(2), "der Druck beim gesperrten Knopf sendet nichts: nur Entfernen und Haken");
        await liste.SammelknopfZeigtAsync(1);
        await liste.SammelknopfIstGesperrtAsync(false);

        await liste.KlickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A");
        await WarteBisAsync(() => liste.Abgeschlossen == 3);
        Assert.That(liste.Loeschanfragen(), Has.Count.EqualTo(1), "D als einzelne Kennung");
        Assert.That(liste.Mengenkoerper(), Is.EqualTo(new[] { Koerper(("B", kennungen, 2), ("C", kennungen, 2)) }));
    }

    // Sa4: der Hinweis hält nur Kennungen aus der Antwort; „weniger“: nur diese stehen im Hinweis und im Rückgängig, die übrigen Zeilen kehren mit dem Nachlesen zurück.
    [Test]
    public async Task Sa4_Wenn_die_Antwort_weniger_Kennungen_nennt_als_gesendet_dann_zaehlt_der_Hinweis_die_Antwort_und_Rueckgaengig_stellt_nur_diese_wieder_her()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        var mi = await fall.MiAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(0, speichereUndHalte: async (_, pfad, koerper) =>
        {
            if (pfad.EndsWith("/wiederherstellen", StringComparison.Ordinal))
            {
                var ids = JsonDocument.Parse(koerper!).RootElement.GetProperty("teilaufgaben").EnumerateArray().Select(eintrag => eintrag.GetString()!).ToArray();
                var wiederhergestellt = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, ids);
                return (wiederhergestellt.Status, wiederhergestellt.Inhalt);
            }

            var antwort = await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (kennungen["B"], 2));
            AufgabeLesen.DannSindEntfernt(antwort, "B");
            return (antwort.Status, antwort.Inhalt);
        });

        await liste.KlickeSammelnAsync();

        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");
        await liste.ZeigtZeilenAsync("A", "C", "D");
        await liste.KlickeRueckgaengigAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        Assert.That(liste.Wiederherstellkoerper(), Is.EqualTo(new[] { JsonSerializer.Serialize(new { teilaufgaben = new[] { kennungen["B"] } }) }), "nur die Kennung aus der Antwort");
    }

    [Test]
    public async Task Sa4_Wenn_die_Antwort_mehr_Kennungen_nennt_als_gesendet_dann_verschwinden_auch_diese_Zeilen_und_der_Hinweis_zaehlt_die_Antwort()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        var mi = await fall.MiAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(0, speichereUndHalte: async (_, _, _) =>
        {
            var antwort = await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (kennungen["B"], 2), (kennungen["C"], 2), (kennungen["D"], 1));
            AufgabeLesen.DannSindEntfernt(antwort, "B", "C", "D");
            return (antwort.Status, antwort.Inhalt);
        });

        await liste.KlickeSammelnAsync();

        await liste.ZeigtEntferntHinweisAsync("3 Teilaufgaben entfernt.");
        await liste.ZeigtZeilenAsync("A");
    }

    // Sa4 a: Fremdtext im Sammelhinweis nur als Zahl; kein Markup wird ausgeführt.
    [Test]
    public async Task Sa4_Wenn_die_Texte_der_erledigten_Zeilen_Markup_enthalten_dann_steht_im_Sammelhinweis_nur_die_Zahl_und_nichts_wird_ausgefuehrt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeErledigteAnAsync(fall, ["A", "<img src=x onerror=window.__x=1>", "[x](javascript:window.__x=2)"],
            ["<img src=x onerror=window.__x=1>", "[x](javascript:window.__x=2)"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SammelknopfZeigtAsync(2);
        await liste.BeobachteAsync(0);

        await liste.KlickeSammelnAsync();

        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        Assert.That(await liste.AusfuehrungsfehlerImHinweisAsync(), Is.EqualTo("0 Elemente, window.__x=undefined"));
        Assert.That(await liste.SichtbarerHinweistextAsync(), Is.EqualTo("2 Teilaufgaben entfernt."));
    }

    // Sa6, E9: nicht bestätigt: alle Zeilen unverändert, eine Meldung mit „Erneut versuchen“ am Sammelknopf, die Wiederholung sendet dieselbe Menge.
    [Test]
    public async Task K5_Sa6_Wenn_das_Sammelentfernen_nicht_bestaetigt_wird_dann_steht_eine_Meldung_am_Sammelknopf_und_die_Wiederholung_sendet_dieselbe_Menge()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        var versuche = 0;
        await liste.BeobachteAsync(0, (methode, _, _) =>
        {
            if (methode != "POST" || Interlocked.Increment(ref versuche) > 1)
            {
                return Task.FromResult<Teilaufgabenausgang?>(null);
            }

            return Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.Serverfehler);
        });

        await liste.KlickeSammelnAsync();

        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.ZeigtSammelmeldungAsync(NichtBestaetigt);
        await liste.SammelknopfZeigtAsync(2);
        await liste.SammelknopfIstGesperrtAsync(true);
        await liste.SammelknopfHatFokusAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(await liste.ErledigtAsync(), Is.EqualTo(new[] { false, true, true, false }), "die Zeilen stehen unverändert da");

        // Ein Haken an D steht jetzt hinter der Sammelaktion in der Reihe; die Wiederholung sendet trotzdem dieselbe Menge (ohne D).
        await liste.KlickeKaestchenAsync("D");
        await liste.SammelknopfZeigtAsync(2);
        await liste.KlickeSammelnErneutAsync();

        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        await liste.ZeigtZeilenAsync("A", "D");
        var koerper = Koerper(("B", kennungen, 2), ("C", kennungen, 2));
        Assert.That(liste.Mengenkoerper(), Is.EqualTo(new[] { koerper, koerper }), "dieselbe Menge, dieselben Stände");
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1), "nie zwei offene Anfragen derselben Handlung");
        await liste.ZeigtKeineAbweisungAsync();
    }

    [Test]
    public async Task K5_Sa6_Wenn_die_erste_Anfrage_doch_ankam_dann_meldet_die_Wiederholung_in_der_Mehrzahl_dass_sie_entfernt_sind_ohne_neuen_Hinweis()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        var mi = await fall.MiAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        var versuche = 0;
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode != "POST" || Interlocked.Increment(ref versuche) > 1)
            {
                return null;
            }

            AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (kennungen["B"], 2), (kennungen["C"], 2)), "B", "C");
            return Teilaufgabenausgang.Abbruch;
        });
        await liste.KlickeSammelnAsync();
        await liste.ZeigtSammelmeldungAsync(NichtBestaetigt);

        await liste.KlickeSammelnErneutAsync();

        await liste.ZeigtAbweisungAsync(SchonEntfernt);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("A", "D");
        await liste.SammelknopfFehltAsync();
        await liste.AusblendschalterHatFokusAsync();
        Assert.That(liste.Mengenkoerper(), Has.Count.EqualTo(2));
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1));
    }

    // K9, Sa10: eine zweite Sitzung sieht Entfernen und Rückgängig ohne Neuladen, ihr Entwurf bleibt, und je Handlung kommt höchstens eine Meldung (40 Entfernte, eine Meldung).
    [Test]
    public async Task K9_Sa10_Wenn_mi_40_erledigte_entfernt_und_rueckgaengig_macht_dann_sieht_der_Superadmin_beides_ohne_Neuladen_sein_Entwurf_bleibt_und_je_Handlung_kommt_eine_Meldung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var texte = new[] { "A" }.Concat(Enumerable.Range(1, 40).Select(nummer => "E" + nummer)).ToArray();
        await LegeErledigteAnAsync(fall, texte, texte.Skip(1).ToArray());
        await using var mi = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        await using var superadmin = await fall.GegebenDerSuperadminImFensterAsync(fall.Rechnung);
        var eigene = mi.Teilaufgaben;
        var fremde = superadmin.Teilaufgaben;
        await eigene.SammelknopfZeigtAsync(40);
        await fremde.SammelknopfZeigtAsync(40);
        await fremde.InstalliereMessungAsync();
        await superadmin.NeuLadenAsync();
        await fremde.SammelknopfZeigtAsync(40);
        await superadmin.Beschreibung.WarteBisDerStromOffenIstAsync();
        await fremde.KlickeStiftAsync("A");
        await fremde.SchreibeInsEditorfeldAsync("Mein halber Gedanke");
        await eigene.BeobachteAsync(0);

        await eigene.KlickeSammelnAsync();
        await eigene.ZeigtEntferntHinweisAsync("40 Teilaufgaben entfernt.");
        await fremde.WarteBisDieFremdeAenderungGelesenIstAsync(1);

        await fremde.ZeigtZeilenAsync("A");
        await fremde.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(await fremde.EditorwertAsync(), Is.EqualTo("Mein halber Gedanke"), "der Entwurf bleibt Zeichen für Zeichen");
        Assert.That(eigene.Mengenkoerper(), Has.Count.EqualTo(1), "40 Zeilen, eine Anfrage");

        await eigene.KlickeRueckgaengigAsync();
        await eigene.ZeigtKeinenEntferntHinweisAsync();
        await fremde.WarteBisDieFremdeAenderungGelesenIstAsync(2);

        await fremde.ZeigtAnzahlAsync(41);
        await fremde.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(await fremde.EditorwertAsync(), Is.EqualTo("Mein halber Gedanke"));
        Assert.That((await fremde.MessungAsync()).Strommeldungen, Is.EqualTo(2), "je Handlung genau eine Meldung, nicht eine je Zeile");
        Assert.That(fremde.Schreibadressen(), Is.Empty);
    }

    // Sa11: die Grenze 100 ist eine Anfrage mit 100 Einträgen.
    [Test]
    public async Task Sa11_Wenn_alle_100_Teilaufgaben_erledigt_sind_dann_geht_eine_Anfrage_mit_100_Eintraegen_hinaus()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var texte = Enumerable.Range(1, 100).Select(nummer => "T" + nummer).ToArray();
        await LegeErledigteAnAsync(fall, texte, texte);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.SammelknopfZeigtAsync(100);
        await liste.BeobachteAsync(0);

        await liste.KlickeSammelnAsync();

        await liste.ZeigtEntferntHinweisAsync("100 Teilaufgaben entfernt.");
        await liste.ZeigtAnzahlAsync(0);
        var koerper = liste.Mengenkoerper();
        Assert.That(koerper, Has.Count.EqualTo(1));
        Assert.That(JsonDocument.Parse(koerper[0]!).RootElement.GetProperty("teilaufgaben").GetArrayLength(), Is.EqualTo(100));
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Is.Empty.Or.EqualTo(""));
    }

    // Nacharbeit 1, Code-Muss 1 (Sa1): die Antwort eines vorausgehenden Ordnen-Zugs bringt den Stand des Servers mit. Hat eine zweite Sitzung B inzwischen wieder
    // geöffnet, darf sie nur die Version nicht allein übernehmen: sonst trägt das Sammeln den neuen Stand für eine Zeile, die der Browser noch erledigt glaubt.
    // Der Ordnen-Zug ist am Server gespeichert, seine Antwort gehalten (kein Warten auf Zeit); danach muss der Server mit 409 abweisen und B und C bleiben.
    [Test]
    public async Task Sa1_Nacharbeit_Wenn_B_waehrend_des_Ordnens_von_einer_zweiten_Sitzung_wieder_geoeffnet_wurde_dann_entfernt_das_Sammeln_weder_B_noch_C()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode == "PATCH")
            {
                angekommen.TrySetResult();
                await frei.Task;
            }

            return null;
        });
        await liste.VerschiebeMitMenueAsync("B", nachOben: false);
        await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(30));
        var geoeffnet = await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], """{"erledigt":false}""");
        Assert.That(geoeffnet.Status, Is.EqualTo(200));
        await liste.SammelknopfZeigtAsync(2);

        await liste.KlickeSammelnAsync();
        frei.SetResult();

        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtAbweisungAsync(Geaendert);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.SammelknopfZeigtAsync(1);
        var bestand = await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung);
        Assert.That(bestand, Does.Contain("|A|").And.Contain("|B|").And.Contain("|C|").And.Contain("|D|"), "B und C bleiben: alles oder nichts");
        Assert.That(await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung), Does.Not.Contain("teilaufgabe.entfernt"), "keine Löschhistorie");
        Assert.That(liste.Mengenkoerper(), Is.EqualTo(new[] { Koerper(("C", kennungen, 2), ("B", kennungen, 2)) }), "B trägt den Stand, den der Browser kannte (B steht nach dem Ordnen hinter C)");
    }

    // Dieselbe Ursache am Einzelweg (Muster-Suche): die Antwort eines Ordnen-Zugs darf auch den Stand für ein einzelnes Entfernen nicht erneuern.
    [Test]
    public async Task Sa1_Nacharbeit_Wenn_B_waehrend_des_Ordnens_wieder_geoeffnet_wurde_dann_entfernt_auch_das_Einzelentfernen_B_nicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode == "PATCH")
            {
                angekommen.TrySetResult();
                await frei.Task;
            }

            return null;
        });
        await liste.VerschiebeMitMenueAsync("B", nachOben: false);
        await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(30));
        var geoeffnet = await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], """{"erledigt":false}""");
        Assert.That(geoeffnet.Status, Is.EqualTo(200));

        await liste.WaehleEntfernenAsync("B");
        frei.SetResult();

        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|B|"), "B bleibt");
        Assert.That(await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung), Does.Not.Contain("teilaufgabe.entfernt"), "keine Löschhistorie");
    }

    // Nacharbeit 1, Code-Muss 2 (UX-Muss, E9): ein Entwurf, der im Halt an einer Zeile der angehaltenen Menge geöffnet wurde, geht nie verloren. Die erfolgreiche
    // Wiederholung sendet unverändert dieselbe Menge; B steht danach mit dem Entwurf und der Meldung „entfernt“ da (nur Verwerfen), er bleibt kopierbar, und nach dem
    // Verwerfen öffnet der Stift an A wieder dessen Editor.
    [Test]
    public async Task K5_Sa6_Nacharbeit_Wenn_im_Halt_an_B_ein_Entwurf_entsteht_dann_bleibt_er_nach_der_erfolgreichen_Wiederholung_bis_zum_Verwerfen_erhalten()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        var versuche = 0;
        await liste.BeobachteAsync(0, (methode, _, _) =>
        {
            if (methode != "POST" || Interlocked.Increment(ref versuche) > 1)
            {
                return Task.FromResult<Teilaufgabenausgang?>(null);
            }

            return Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.Abbruch);
        });
        await liste.KlickeSammelnAsync();
        await liste.ZeigtSammelmeldungAsync(NichtBestaetigt);
        const string Entwurf = "Mein halber Gedanke zu B <b>fett</b> ä";
        await liste.KlickeStiftAsync("B");
        await liste.SchreibeInsEditorfeldAsync(Entwurf);

        await liste.KlickeSammelnErneutAsync();

        await liste.ZeigtEntferntHinweisAsync("2 Teilaufgaben entfernt.");
        await liste.KlickeHinweisSchliessenAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(await liste.EditorwertAsync(), Is.EqualTo(Entwurf), "der Entwurf bleibt zeichengetreu stehen und kopierbar");
        await Assertions.Expect(liste.Editorfeld).ToHaveAttributeAsync("readonly", "");
        var koerper = Koerper(("B", kennungen, 2), ("C", kennungen, 2));
        Assert.That(liste.Mengenkoerper(), Is.EqualTo(new[] { koerper, koerper }), "dieselbe Menge, dieselben Stände");

        await liste.KlickeAsync("Verwerfen");

        await liste.KeinEditorAsync();
        await liste.ZeigtZeilenAsync("A", "D");
        await liste.KlickeStiftAsync("A");
        await liste.EditorfeldIstFokussiertAsync();
        Assert.That(await liste.EditorwertAsync(), Is.EqualTo("A"));
    }

    // Nacharbeit 2, Code-Muss: die Schreibsperre des Entwurfs gilt für jeden Speicherweg. Während die Wiederholung läuft (angehalten), steht das Feld schreibgeschützt da;
    // Enter darf keinen Text-PATCH einreihen. Lehnt der Server die Wiederholung mit 409 ab (C inzwischen von einer zweiten Sitzung geöffnet), bleibt B in Stand 2,
    // und der Entwurf steht zeichengetreu und wieder editierbar da. Die Wiederholung ist gehalten (kein Warten auf Zeit).
    [Test]
    public async Task Sa6_Nacharbeit2_Wenn_im_Halt_der_Wiederholung_im_gesperrten_Feld_Enter_gedrueckt_wird_dann_geht_kein_Text_PATCH_hinaus_und_der_Entwurf_bleibt_nach_dem_409_erhalten()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeErledigteAnAsync(fall, ["A", "B", "C", "D"], ["B", "C"]);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        var versuche = 0;
        var textPatches = 0;
        var wiederholungAngekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var wiederholungFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await liste.BeobachteAsync(0, async (methode, _, _) =>
        {
            if (methode == "PATCH")
            {
                Interlocked.Increment(ref textPatches);
                return null;
            }

            if (Interlocked.Increment(ref versuche) == 1)
            {
                return Teilaufgabenausgang.Abbruch;
            }

            wiederholungAngekommen.TrySetResult();
            await wiederholungFrei.Task;
            return null;
        });
        await liste.KlickeSammelnAsync();
        await liste.ZeigtSammelmeldungAsync(NichtBestaetigt);
        const string Entwurf = "Mein halber Gedanke zu B <b>fett</b> ä";
        await liste.KlickeStiftAsync("B");
        await liste.SchreibeInsEditorfeldAsync(Entwurf);
        await liste.KlickeSammelnErneutAsync();
        await wiederholungAngekommen.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await Assertions.Expect(liste.Editorfeld).ToHaveAttributeAsync("readonly", "");

        await liste.Editorfeld.FocusAsync();
        await liste.DrueckeAsync("Enter");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["C"], """{"erledigt":false}"""), 200, "C", false, 3);
        wiederholungFrei.SetResult();

        await liste.ZeigtAbweisungAsync(Geaendert);
        await Assertions.Expect(liste.Editorfeld).ToBeEditableAsync();
        Assert.That(await liste.EditorwertAsync(), Is.EqualTo(Entwurf), "der Entwurf bleibt zeichengetreu stehen");
        Assert.That(textPatches, Is.EqualTo(0), "im gesperrten Feld geht kein Text-PATCH hinaus");
        var bestand = await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung);
        Assert.That(bestand, Does.Contain("|B|1|2"), "B bleibt unverändert in Stand 2");
        Assert.That(await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung), Does.Not.Contain("teilaufgabe.entfernt"), "keine Löschhistorie");
    }

    private static string Koerper(params (string Text, IReadOnlyDictionary<string, string> Kennungen, int Version)[] eintraege) =>
        JsonSerializer.Serialize(new { teilaufgaben = eintraege.Select(eintrag => new { id = eintrag.Kennungen[eintrag.Text], version = eintrag.Version }) });

    // Legt die Teilaufgaben über die Wege der Anwendung an und hakt die genannten ab (Stand 2).
    private static async Task<Dictionary<string, string>> LegeErledigteAnAsync(AufgabeLesen fall, string[] texte, string[] erledigte)
    {
        var mi = await fall.MiAsync();
        var kennungen = new Dictionary<string, string>();
        foreach (var text in texte)
        {
            var antwort = await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, text);
            kennungen[text] = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, text, false, 1));
        }

        foreach (var text in erledigte)
        {
            AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, kennungen[text], """{"erledigt":true}"""), 200, text, true, 2);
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
