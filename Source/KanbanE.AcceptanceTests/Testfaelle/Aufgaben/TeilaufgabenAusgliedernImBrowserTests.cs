using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00088 K12–K14 im Browser (I0229 F0030, B0865–B0869): eine Teilaufgabe im Aufgabenfenster als eigene Aufgabe ausgliedern. Browser-Eigenes (Menüeintrag, Bedienung per Maus
// und Tastatur, Fokus, Ansage, Hinweis mit Verweis, verzögerter Server, zweite Sitzung); der Weg selbst ist in F0028 über die API geprüft. Zeilen der Angriffsmatrix I0229
// (F1–F9) im Namen. Wortlaute stehen wörtlich im Test (PO-Entscheidung vom 2026-12-07, Artboard D0011 #teilaufgaben-ausgliedern-*).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabenAusgliedernImBrowserTests
{
    private const string Geaendert = "Die Teilaufgabe wurde inzwischen geändert. Es wurde nichts ausgegliedert.";
    private const string OhneRecht = "Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.";
    private const string BoardFehlt = "Board nicht gefunden. Es wurde nichts ausgegliedert.";
    private const string NichtBestaetigt = "Das Ausgliedern konnte nicht bestätigt werden. Die Teilaufgabe kann trotzdem als Aufgabe ausgegliedert worden sein.";
    private const string NichtMehrVorhanden = "Diese Teilaufgabe ist nicht mehr vorhanden.";
    private const string NichtMehrVorhandenNachUnbestaetigt = "Diese Teilaufgabe ist nicht mehr vorhanden. Sie kann bereits ausgegliedert oder entfernt worden sein.";
    private const string BereitsAusgegliedert = "Diese Teilaufgabe wurde bereits als Aufgabe ausgegliedert und kann nicht wiederhergestellt werden.";
    private const string FremdEntfernt = "Diese Teilaufgabe wurde inzwischen entfernt.";

    [Test]
    public async Task K12_B0865_Wenn_mi_das_Zeilenmenue_von_B_oeffnet_dann_ist_Als_Aufgabe_ausgliedern_der_letzte_Eintrag_und_die_Pfeiltasten_wandern_ueber_ihn()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);

        await liste.OeffneDasZeilenmenueAsync("B");

        Assert.That(await liste.MenueeintraegeAsync("B"), Is.EqualTo(new[] { "↑ nach oben", "↓ nach unten", "Entfernen", "Als Aufgabe ausgliedern" }), "zuletzt, nach „Entfernen“");
        Assert.That(await liste.NameDesEintragsAsync("B"), Is.EqualTo("Teilaufgabe B als Aufgabe ausgliedern"));
        await liste.EintragIstZielgrossAsync("B");
        await liste.DrueckeAsync("ArrowUp");
        await Assertions_Eintrag(liste, "B");
        await liste.DrueckeAsync("ArrowDown");
        await liste.FokusIstAsync("hoch@B");
        await liste.DrueckeAsync("Escape");
        await liste.MenueIstGeschlossenAsync();
        await liste.GriffIstFokussiertAsync("B");
        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(liste.Schreibadressen(), Is.Empty, "Esc und Pfeile rufen nichts auf");
    }

    [Test]
    public async Task K12_B0865_F4_Wenn_jb_eingeladen_ist_dann_fehlt_der_Eintrag_im_ganzen_Abschnitt_und_bei_mi_fehlt_er_an_einer_Zeile_mit_eigenem_Entwurf()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B");
        await using (var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board"))
        {
            await jb.Teilaufgaben.ZeigtZeilenAsync("A", "B");
            await jb.Teilaufgaben.AusgliedernFehltImGanzenAbschnittAsync();
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.MenuebietetAusgliedernAnAsync("B", true);
        await liste.KlickeStiftAsync("B");
        await liste.EditorfeldIstFokussiertAsync();
        await liste.MenuebietetAusgliedernAnAsync("B", false);
        await liste.MenuebietetAusgliedernAnAsync("A", true);
        await liste.Editorfeld.FocusAsync();
        await liste.DrueckeAsync("Escape");
        await liste.KeinEditorAsync();
        await liste.MenuebietetAusgliedernAnAsync("B", true);
    }

    [Test]
    public async Task K12_B0865_F4_Wenn_die_Anlage_von_B_noch_nicht_bestaetigt_ist_dann_bietet_das_Menue_Entfernen_aber_nicht_Als_Aufgabe_ausgliedern()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtLeerzustandAsync();
        await liste.BeobachteAsync(1500);

        await liste.LegeAnAsync("B");
        await liste.ZeigtZeilenAsync("B");
        await liste.MenuebietetEntfernenAnAsync("B", true);
        await liste.MenuebietetAusgliedernAnAsync("B", false);
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.MenuebietetAusgliedernAnAsync("B", true);
        Assert.That(liste.Ausgliederanfragen(), Is.Empty);
    }

    [Test]
    public async Task K12_B0865_F4_Wenn_die_Adresse_ein_Board_nennt_das_die_Aufgabe_nicht_traegt_dann_fehlt_der_Eintrag_obwohl_Entfernen_da_ist()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B");
        var fremd = await fall.GegebenMiHatBoardAngelegtAsync("Vertrieb");
        await using var seite = await fall.GegebenMiImBrowserAsync($"/#/board/{fremd}/aufgabe/{fall.Rechnung}", "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.BeobachteAsync(0);

        await liste.MenuebietetEntfernenAnAsync("B", true);
        await liste.MenuebietetAusgliedernAnAsync("B", false);
        await liste.AusgliedernFehltImGanzenAbschnittAsync();
    }

    [Test]
    public async Task K12_B0866_Wenn_mi_bei_langsamem_Server_per_Maus_B_ausgliedert_dann_bleibt_B_bis_zur_Antwort_ohne_Rueckfrage_mit_einer_Anfrage_und_danach_steht_der_Hinweis_mit_Verweis_ohne_Rueckgaengig()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        liste.ZaehleBrowserdialoge();
        await liste.BeobachteAsync(2000);

        await liste.WaehleAusgliedernAsync("B");

        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeileWirdAusgegliedertAsync("B");
        await liste.ZaehlerZeigtAsync("0/3");
        await liste.FokusIstAsync("li@B");
        await liste.KeineRueckfrageAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await WarteBisAsync(() => liste.Ausgliederanfragen().Count == 1);
        Assert.That(liste.Ausgliederanfragen(), Is.EqualTo(new[] { ($"/api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen["B"]}/ausgliedern", "{\"board\":\"entwicklung\",\"version\":1}") }),
            "F3: genau eine Anfrage, Kennung aus dem Modell, Slug aus der Adresse, Stand beim Senden, kein Text, keine Spalte");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZaehlerZeigtAsync("0/2");
        await liste.FokusIstAsync("kaestchen@C");
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");
        await liste.HinweisHatKeinenFokusAsync();
        var neu = NeueAufgabe(await liste.AusgliederverweisAsync());
        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(1), "keine zweite Anfrage");
        Assert.That(liste.Browserdialoge, Is.Zero, "kein confirm, alert oder beforeunload");
        Assert.That(liste.Wiederherstellkoerper(), Is.Empty, "F6: nach dem Hinweis geht kein Wiederherstellen hinaus");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Not.Contain("|B|").And.Contain("|A|").And.Contain("|C|"));
        var gelesen = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(await fall.MiAsync(), neu.ToString()));
        Assert.That(gelesen.GetProperty("titel").GetString(), Is.EqualTo("B"), "der Verweis nennt die neue Aufgabe");

        await liste.KlickeAusgliederverweisAsync();
        await seite.Aufgabenfenster.WartetAufAdresseMitEndeAsync($"/aufgabe/{neu}");
        await seite.Aufgabenfenster.GenauEinSichtbarerDialogHeisstAsync("entwicklung#3 B");
    }

    [Test]
    public async Task K12_B0866_Wenn_mi_an_B_per_Tastatur_Menue_Pfeile_Enter_ausgliedert_dann_geschieht_dasselbe_ohne_Rueckfrage_und_der_Fokus_liegt_auf_C()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        liste.ZaehleBrowserdialoge();
        await liste.BeobachteAsync(1000);

        await liste.WaehleAusgliedernPerTastaturAsync("B");

        await liste.ZeileWirdAusgegliedertAsync("B");
        await liste.KeineRueckfrageAsync();
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.FokusIstAsync("kaestchen@C");
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");
        await liste.HinweisHatKeinenFokusAsync();
        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(1));
        Assert.That(liste.Browserdialoge, Is.Zero);
    }

    [Test]
    public async Task K12_F8_Wenn_die_letzte_Zeile_ausgegliedert_wird_dann_liegt_der_Fokus_auf_der_vorigen_dann_im_Feld_nie_auf_BODY_und_ein_zweites_Ausgliedern_ersetzt_den_Hinweis()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);

        await liste.WaehleAusgliedernAsync("C");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.FokusIstAsync("kaestchen@B");
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "C");

        await liste.WaehleAusgliedernAsync("B");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtZeilenAsync("A");
        await liste.FokusIstAsync("kaestchen@A");
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#4", "B");
        Assert.That(await liste.AnzahlEntferntHinweiseAsync(), Is.EqualTo(1), "ein zweites Ausgliedern ersetzt den Hinweis");

        await liste.WaehleAusgliedernAsync("A");
        await WarteBisAsync(() => liste.Abgeschlossen == 3);
        await liste.ZeigtAnzahlAsync(0);
        await liste.FokusLiegtImFeldAsync();
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#5", "A");
        Assert.That(await liste.FokusAsync(), Is.Not.EqualTo("BODY"));
    }

    [Test]
    public async Task K12_F6_Wenn_ein_Entfernt_Hinweis_steht_und_B_ausgegliedert_wird_dann_ersetzt_der_Ausgliederhinweis_ihn_ohne_Rueckgaengig_und_umgekehrt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);

        await liste.WaehleEntfernenAsync("A");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „A“ entfernt.");
        await liste.WaehleAusgliedernAsync("B");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);

        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");
        await liste.KeinKnopfAsync("Rückgängig");
        await liste.WaehleEntfernenAsync("C");
        await WarteBisAsync(() => liste.Abgeschlossen == 3);
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „C“ entfernt.");
        Assert.That(await liste.AnzahlEntferntHinweiseAsync(), Is.EqualTo(1));
        await liste.KlickeRueckgaengigAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.ZeigtZeilenAsync("C");
        Assert.That(liste.Wiederherstellkoerper(), Has.Count.EqualTo(1), "nur das Entfernen von C wurde rückgängig gemacht");
    }

    [Test]
    public async Task K12_Wenn_Hinweis_schliessen_oder_Esc_im_Hinweis_gewaehlt_wird_dann_schliesst_nur_der_Hinweis_und_der_Verweis_ist_per_Tastatur_erreichbar()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0);
        await liste.WaehleAusgliedernAsync("B");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");
        await liste.InstalliereUhrAsync();
        await liste.HalteDieUhrAnAsync();
        await liste.LasseDieUhrLaufenAsync(60_000);
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");

        await liste.FokussiereAusgliederverweisAsync();
        await liste.DrueckeAsync("Tab");
        await liste.HinweisSchliessenIstFokussiertAsync();
        await liste.FokussiereAusgliederverweisAsync();
        await liste.DrueckeAsync("Escape");

        await liste.ZeigtKeinenEntferntHinweisAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await liste.FokusLiegtImFeldAsync();
        await liste.ZeigtZeilenAsync("A", "C");

        await liste.WaehleAusgliedernAsync("A");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#4", "A");
        await liste.KlickeHinweisSchliessenAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("C");
        await liste.ZeigtKeinenEntferntHinweisAsync();
    }

    [Test]
    public async Task K12_Wenn_B_abgehakt_und_sofort_ausgegliedert_wird_dann_geht_der_Haken_vorher_hinaus_und_das_Ausgliedern_traegt_den_Stand_danach()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(800);

        await liste.KlickeKaestchenAsync("B");
        await liste.WaehleAusgliedernAsync("B");

        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");
        Assert.That(liste.Ausgliederanfragen(), Is.EqualTo(new[] { ($"/api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen["B"]}/ausgliedern", "{\"board\":\"entwicklung\",\"version\":2}") }));
        Assert.That(liste.Schreibadressen()[0], Does.StartWith("PATCH "), "erst der Haken");
    }

    [Test]
    public async Task K13_B1_Wenn_der_Superadmin_B_aendert_waehrend_der_Haken_von_mi_unterwegs_ist_dann_wird_B2_nicht_ausgegliedert_und_bleibt_abgehakt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        using var hakenFreigeben = new SemaphoreSlim(0);
        await liste.BeobachteAsync(0, async (methode, nummer, _) =>
        {
            if (methode == "PATCH" && nummer == 1)
            {
                await hakenFreigeben.WaitAsync(TimeSpan.FromSeconds(20));
            }

            return null;
        });
        var vorher = await fall.BestandAsync();

        await liste.KlickeKaestchenAsync("B");
        await liste.WaehleAusgliedernAsync("B");
        await liste.ZeileWirdAusgegliedertAsync("B");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], "{\"text\":\"B2\"}"), 200, "B2", false, 2);
        hakenFreigeben.Release();
        await WarteBisAsync(() => liste.Abgeschlossen == 2);

        await liste.ZeigtZeilenAsync("A", "B2", "C");
        await liste.ZeigtAbweisungAsync(Geaendert);
        await liste.ZeileWirdNichtAusgegliedertAsync("B2");
        await liste.ZaehlerZeigtAsync("1/3");
        Assert.That(liste.Ausgliederanfragen().Select(anfrage => anfrage.Koerper), Is.EqualTo(new[] { "{\"board\":\"entwicklung\",\"version\":1}" }), "der Stand der Zeile ist der gesehene, nicht der des fremden Textes");
        Assert.That((await fall.BestandAsync())[0], Is.EqualTo(vorher[0]), "keine neue Aufgabe");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|B2|1|"), "B2 bleibt abgehakt an der Quelle");
    }

    [Test]
    public async Task K12_F2_Wenn_Als_Aufgabe_ausgliedern_doppelt_geklickt_oder_die_Taste_gehalten_wird_dann_geht_hoechstens_eine_Anfrage_hinaus_und_es_entsteht_eine_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C", "D");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C", "D");
        await liste.BeobachteAsync(1000);
        var vorher = await fall.BestandAsync();

        await liste.OeffneDasZeilenmenueAsync("B");
        await liste.ZeileMit("B").Locator(".teilaufgaben-ausgliedern").ClickAsync(new() { ClickCount = 2 });
        await WarteBisAsync(() => liste.Abgeschlossen >= 1);
        await liste.ZeigtZeilenAsync("A", "C", "D");

        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(1), "Doppelklick: genau eine Anfrage");
        Assert.That(liste.Schreibadressen(), Has.Count.EqualTo(1), "der zweite Klick löst nichts anderes aus");
        await liste.KeinEditorAsync();

        await liste.FuelleDasFeldOhneFokusAsync("Neu");
        await liste.FokussiereGriffAsync("C");
        await liste.DrueckeAsync("Enter");
        for (var schritt = 0; schritt < 4; schritt++)
        {
            await liste.DrueckeAsync("ArrowDown");
        }

        await liste.HalteTasteGedruecktAsync("Enter", 4);
        await WarteBisAsync(() => liste.Abgeschlossen >= 2);
        await liste.ZeigtZeilenAsync("A", "D");

        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(2), "gehaltene Taste: ein Ausgliedern");
        Assert.That(liste.Anlegeanfragen().Where(pfad => !pfad.EndsWith("/ausgliedern", StringComparison.Ordinal)), Is.Empty, "die gehaltene Taste legt im Feld nichts an");
        var nachher = await fall.BestandAsync();
        Assert.That(nachher[0] - vorher[0], Is.EqualTo(2), "zwei Aufgaben für zwei Handlungen");
    }

    [Test]
    public async Task K12_F3_Wenn_der_Text_eine_fremde_Kennung_enthaelt_dann_traegt_die_Anfrage_nur_die_Kennung_des_Modells_den_Slug_der_Adresse_und_den_Stand()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var c = await LegeAnAsync(fall, "C");
        var tueckisch = $"data-id=\"{c["C"]}\" \"teilaufgabeId\":\"{c["C"]}\" \"board\":\"personal\"";
        var kennungen = await LegeAnAsync(fall, tueckisch);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtAnzahlAsync(2);
        await liste.BeobachteAsync(0);

        await liste.WaehleAusgliedernAsync(tueckisch);
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        Assert.That(liste.Ausgliederanfragen(), Is.EqualTo(new[] { ($"/api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen[tueckisch]}/ausgliedern", "{\"board\":\"entwicklung\",\"version\":1}") }));
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain(c["C"]).And.Not.Contain(kennungen[tueckisch]));
    }

    [Test]
    public async Task K12_F3_Wenn_das_Fenster_an_der_Adresse_des_zweiten_Boards_der_Aufgabe_offen_ist_dann_traegt_die_Anfrage_dieses_Board_und_der_Verweis_fuehrt_dorthin()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B");
        await using var seite = await fall.ImBrowserAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort, $"/#/board/personal/aufgabe/{fall.Rechnung}", "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B");
        await liste.BeobachteAsync(0);

        await liste.WaehleAusgliedernAsync("B");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtZeilenAsync("A");
        Assert.That(liste.Ausgliederanfragen(), Is.EqualTo(new[] { ($"/api/aufgaben/{fall.Rechnung}/teilaufgaben/{kennungen["B"]}/ausgliedern", "{\"board\":\"personal\",\"version\":1}") }),
            "das Board der Adresse, nicht das erste der Aufgabe");
        Assert.That(await liste.AusgliederverweisAsync(), Does.Match("^#/board/personal/aufgabe/[0-9a-f-]{36}$"));
    }

    [Test]
    public async Task K12_F1_Wenn_der_Titel_wie_Markup_aussieht_oder_lang_ist_dann_steht_der_Hinweis_als_Text_mit_genau_einem_Verweis_und_ohne_Skript()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        const string bild = "<img src=x onerror=\"window.__x=1\">";
        const string gestaltet = "**fett** [x](javascript:window.__x=1) `code` &amp; <script>window.__x=1</script>";
        var smileys = string.Concat(Enumerable.Repeat("😀", 500));
        await LegeAnAsync(fall, bild, gestaltet, smileys);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtAnzahlAsync(3);
        await liste.BeobachteAsync(0);

        await liste.WaehleAusgliedernAsync(bild);
        await WarteBisAsync(() => liste.Abgeschlossen == 1);
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", bild);
        await liste.AusgliederhinweisIstReinerTextAsync();
        Assert.That(await liste.AusgliederverweisAsync(), Does.Match("^#/board/entwicklung/aufgabe/[0-9a-f-]{36}$"), "Slug und Kennung der Antwort, nie der Titel");

        await liste.WaehleAusgliedernBeiAnfangAsync("fett");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#4", gestaltet);
        await liste.AusgliederhinweisIstReinerTextAsync();
        Assert.That(await liste.AusgliederverweisAsync(), Does.Not.Contain("javascript").And.Not.Contain("script"));

        await liste.WaehleAusgliedernBeiAnfangAsync("😀");
        await WarteBisAsync(() => liste.Abgeschlossen == 3);
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#5", string.Concat(Enumerable.Repeat("😀", 199)) + "…");
        await liste.AusgliederhinweisIstReinerTextAsync();
    }

    [Test]
    public async Task K12_F1_Wenn_der_Titel_ohne_Leerzeichen_200_Zeichen_lang_ist_dann_bricht_der_Hinweis_bei_320_px_um_ohne_waagerechtes_Scrollen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var lang = new string('w', 250);
        await LegeAnAsync(fall, lang);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtAnzahlAsync(1);
        await liste.BeobachteAsync(0);
        await liste.SetzeSchirmbreiteAsync(320);

        await liste.WaehleAusgliedernBeiAnfangAsync("www");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", new string('w', 199) + "…");
        Assert.That(await liste.AusgliederhinweisIstImVierEckAsync(), Is.True, "kein waagerechtes Scrollen, der Hinweis bricht um");
    }

    [Test]
    public async Task K13_B0868_Wenn_der_Superadmin_den_Text_von_B_aendert_bevor_mi_ausgliedert_dann_wird_nichts_ausgegliedert_das_Fenster_zeigt_B2_ohne_Rueckfrage_und_ein_erneutes_Ausgliedern_legt_B2_an()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        liste.ZaehleBrowserdialoge();
        await liste.BeobachteAsync(2000);
        var vorher = await fall.BestandAsync();

        await liste.WaehleAusgliedernAsync("B");
        await liste.ZeileWirdAusgegliedertAsync("B");
        await liste.KlickeStiftAsync("A");
        await liste.SchreibeInsEditorfeldAsync("Mein halber Gedanke");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], "{\"text\":\"B2\"}"), 200, "B2", false, 2);
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtZeilenAsync("A", "B2", "C");
        Assert.That(await liste.EditorwertAsync(), Is.EqualTo("Mein halber Gedanke"), "der Entwurf an einer anderen Zeile bleibt Zeichen für Zeichen");
        await liste.ZeigtAbweisungAsync(Geaendert);
        Assert.That(await liste.AbweisungstextAsync(), Is.EqualTo(Geaendert));
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.KeinKnopfAsync("Neu laden");
        await liste.KeinKnopfAsync("Meine Fassung speichern");
        await liste.ZeileWirdNichtAusgegliedertAsync("B2");
        await liste.FokusIstAsync("entwurf@A"); // wer im Entwurf tippt, behält den Fokus: die Abweisung nimmt ihn nicht
        Assert.That(liste.Browserdialoge, Is.Zero, "keine Rückfrage");
        Assert.That((await fall.BestandAsync())[0], Is.EqualTo(vorher[0]), "nichts ausgegliedert");

        await liste.WaehleAusgliedernAsync("B2");
        await WarteBisAsync(() => liste.Abgeschlossen == 2);
        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B2");
        await liste.ZeigtKeineAbweisungAsync();
        Assert.That(liste.Ausgliederanfragen().Select(anfrage => anfrage.Koerper), Is.EqualTo(new[] { "{\"board\":\"entwicklung\",\"version\":1}", "{\"board\":\"entwicklung\",\"version\":2}" }));
    }

    [Test]
    public async Task K13_B0868_Wenn_mi_vor_dem_Senden_das_Recht_verliert_dann_steht_B_mit_dem_Rechtshinweis_an_der_Zeile_ohne_Hinweis_und_ohne_Schreibaktionen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "POST" ? Teilaufgabenausgang.RechtFehlt : null));

        await liste.WaehleAusgliedernAsync("B");

        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtMeldungAnZeileAsync("B", OhneRecht);
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.AusblendschalterHatFokusAsync();
        await liste.EntfernenFehltImGanzenAbschnittAsync();
        await liste.AusgliedernFehltImGanzenAbschnittAsync();
        await liste.HatKeineEingabeAsync();
        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task K13_B0868_F5_Wenn_der_Server_das_Board_nicht_findet_dann_steht_der_Satz_ohne_Boardangaben_B_bleibt_und_der_Fokus_liegt_am_Griff()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "POST" ? Teilaufgabenausgang.BoardWeg : null));

        await liste.WaehleAusgliedernAsync("B");

        await liste.ZeigtAbweisungAsync(BoardFehlt);
        Assert.That(await liste.AbweisungstextAsync(), Is.EqualTo(BoardFehlt));
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.FokusIstAsync("griff@B");
        await liste.ZeileWirdNichtAusgegliedertAsync("B");
        Assert.That(await liste.AbweisungstextAsync(), Does.Not.Contain("entwicklung").IgnoreCase, "kein Slug, kein Boardtitel");
    }

    [Test]
    public async Task K13_B0868_F2_Wenn_der_Superadmin_B_ausgliedert_bevor_die_Anfrage_von_mi_ankommt_dann_zeigt_das_Fenster_den_Satz_ohne_Erfolgshinweis_und_es_entsteht_nur_eine_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var kennungen = await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.InstalliereMessungAsync();
        await seite.NeuLadenAsync();
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await liste.BeobachteAsync(4000);
        var vorher = await fall.BestandAsync();

        await liste.WaehleAusgliedernAsync("B");
        await liste.ZeileWirdAusgegliedertAsync("B");
        AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(fall.Superadmin, fall.Rechnung, kennungen["B"], "entwicklung", 1), "B", "entwicklung", "Zu erledigen");
        await liste.WarteBisDieFremdeAenderungGelesenIstAsync(1);
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeileWirdAusgegliedertAsync("B");
        await WarteBisAsync(() => liste.Abgeschlossen == 1);

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtAbweisungAsync(NichtMehrVorhanden);
        Assert.That(await liste.AbweisungstextAsync(), Is.EqualTo(NichtMehrVorhanden), "ohne unbestätigten Ausgang steht nur der erste Satz");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.FokusLiegtImFeldAsync();
        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(1));
        Assert.That((await fall.BestandAsync())[0] - vorher[0], Is.EqualTo(1), "nur die Aufgabe des Superadmins");
    }

    [TestCase(Teilaufgabenausgang.Abbruch, TestName = "K13_B0868_F5_Netzabbruch_nach_dem_Commit")]
    [TestCase(Teilaufgabenausgang.Serverfehler, TestName = "K13_B0868_F5_Serverfehler_nach_dem_Commit")]
    public async Task K13_B0868_Wenn_der_Ausgang_nicht_bestaetigt_wird_dann_haelt_die_Reihe_mit_Erneut_versuchen_und_die_Wiederholung_legt_hoechstens_eine_Aufgabe_an_und_meldet_den_moeglichen_Stand(Teilaufgabenausgang ausgang)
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
            if (methode != "POST" || Interlocked.Increment(ref versuche) > 1)
            {
                return null;
            }

            // Der Server hat ausgegliedert, die Antwort geht verloren.
            AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, kennungen["B"], "entwicklung", 1), "B", "entwicklung", "Zu erledigen");
            return ausgang;
        });
        var vorher = await fall.BestandAsync();

        await liste.WaehleAusgliedernAsync("B");

        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.ZeigtMeldungAnZeileAsync("B", NichtBestaetigt);
        await liste.ZeigtKnopfAsync("Erneut versuchen");
        await liste.KeinKnopfAsync("Entfernen");
        await liste.AusgliedernFehltImGanzenAbschnittAsync();
        await liste.ZeigtKeinenEntferntHinweisAsync();
        await liste.FokusIstAsync("erneut@B");
        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtAbweisungAsync(NichtMehrVorhandenNachUnbestaetigt);
        Assert.That(await liste.AbweisungstextAsync(), Is.EqualTo(NichtMehrVorhandenNachUnbestaetigt), "nach unbestätigtem Ausgang beide Sätze");
        await liste.ZeigtKeinenEntferntHinweisAsync();
        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(2));
        Assert.That(liste.Ausgliederanfragen().Distinct().Count(), Is.EqualTo(1), "dasselbe Ausgliedern");
        Assert.That(liste.HoechstensGleichzeitig, Is.EqualTo(1), "nie parallel");
        Assert.That((await fall.BestandAsync())[0] - vorher[0], Is.EqualTo(1), "höchstens eine Aufgabe");
    }

    [Test]
    public async Task K13_B0868_Wenn_die_erste_Anfrage_nicht_ankam_dann_gliedert_die_Wiederholung_aus_und_es_entsteht_genau_eine_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        var versuche = 0;
        await liste.BeobachteAsync(0, (methode, _, _) =>
            Task.FromResult<Teilaufgabenausgang?>(methode == "POST" && Interlocked.Increment(ref versuche) == 1 ? Teilaufgabenausgang.Serverfehler : null));
        var vorher = await fall.BestandAsync();

        await liste.WaehleAusgliedernAsync("B");
        await liste.ZeigtMeldungAnZeileAsync("B", NichtBestaetigt);
        await liste.FokusIstAsync("erneut@B");
        await liste.KlickeAsync("Erneut versuchen");

        await liste.ZeigtZeilenAsync("A", "C");
        await liste.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");
        await liste.ZeigtKeineAbweisungAsync();
        Assert.That(liste.Ausgliederanfragen(), Has.Count.EqualTo(2));
        Assert.That((await fall.BestandAsync())[0] - vorher[0], Is.EqualTo(1), "höchstens eine Aufgabe");
    }

    [Test]
    public async Task K13_B0868_Wenn_Rueckgaengig_mit_409_bereits_ausgegliedert_abgewiesen_wird_dann_steht_der_Satz_am_Hinweis_ohne_neues_Rueckgaengig_und_der_Fokus_liegt_auf_Hinweis_schliessen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await LegeAnAsync(fall, "A", "B", "C");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var liste = seite.Teilaufgaben;
        await liste.ZeigtZeilenAsync("A", "B", "C");
        await liste.BeobachteAsync(0, (methode, _, _) => Task.FromResult<Teilaufgabenausgang?>(methode == "POST" ? Teilaufgabenausgang.BereitsAusgegliedert : null));
        await liste.WaehleEntfernenAsync("B");
        await liste.ZeigtEntferntHinweisAsync("Teilaufgabe „B“ entfernt.");

        await liste.KlickeRueckgaengigAsync();

        await liste.ZeigtHinweisMitMeldungAsync("Teilaufgabe „B“ entfernt.", BereitsAusgegliedert);
        await liste.ZeigtAbweisungAsync(BereitsAusgegliedert);
        await liste.RueckgaengigFehltAmHinweisAsync();
        await liste.HinweisSchliessenIstFokussiertAsync();
        await liste.ZeigtZeilenAsync("A", "C");
        Assert.That(liste.Wiederherstellkoerper(), Has.Count.EqualTo(1), "keine erneute Wiederherstellung angeboten");
    }

    [Test]
    public async Task K14_Wenn_der_Superadmin_einen_Entwurf_an_A_hat_und_mi_B_ausgliedert_dann_verschwindet_B_beim_Superadmin_ohne_Neuladen_ohne_Hinweis_der_Entwurf_bleibt_und_es_kommt_eine_Meldung()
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
        await fremde.BeobachteAsync(0);
        await fremde.KlickeStiftAsync("A");
        await fremde.SchreibeInsEditorfeldAsync("Mein halber Gedanke");
        await eigene.BeobachteAsync(0);

        await eigene.WaehleAusgliedernAsync("B");
        await WarteBisAsync(() => eigene.Abgeschlossen == 1);
        await eigene.ZeigtAusgliederhinweisAsync("entwicklung#3", "B");
        await fremde.WarteBisDieFremdeAenderungGelesenIstAsync(1);

        await fremde.ZeigtZeilenAsync("A", "C");
        await fremde.ZeigtKeinenEntferntHinweisAsync();
        await fremde.ZaehlerZeigtAsync("0/2");
        Assert.That(await fremde.EditorwertAsync(), Is.EqualTo("Mein halber Gedanke"), "der Entwurf bleibt Zeichen für Zeichen");
        Assert.That((await fremde.MessungAsync()).Strommeldungen, Is.EqualTo(1), "je Board genau eine Meldung `aufgabe.geaendert`");
        Assert.That(fremde.Schreibadressen(), Is.Empty);
    }

    [Test]
    public async Task K14_F7_Wenn_der_Superadmin_einen_Entwurf_an_B_hat_und_mi_B_ausgliedert_dann_bleibt_der_Entwurf_mit_Meldung_und_Speichern_ist_nicht_moeglich()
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
        await eigene.BeobachteAsync(0);

        await eigene.WaehleAusgliedernAsync("B");
        await WarteBisAsync(() => eigene.Abgeschlossen == 1);

        await fremde.ZeigtMeldungAsync(FremdEntfernt);
        await fremde.ZeigtZaehlerlosenEntwurfAsync("Rückmeldung mit dem Team abstimmen.");
        await fremde.ZaehlerZeigtAsync("0/2");
        await fremde.KeinSpeichernAmEntwurfAsync();
        await fremde.ZeigtKnopfAsync("Verwerfen");
        await fremde.ZeigtKeinenEntferntHinweisAsync();
        await fremde.Editorfeld.PressAsync("Enter");
        Assert.That(fremde.Schreibadressen(), Is.Empty, "kein PATCH, der 404 liefert und den Entwurf verwirft");
        await fremde.KlickeAsync("Verwerfen");
        await fremde.KeinEditorAsync();
        await fremde.ZeigtZeilenAsync("A", "C");
    }

    [Test]
    public async Task K11_F9_Wenn_die_Quelle_nach_dem_Oeffnen_der_neuen_Aufgabe_unsichtbar_wird_dann_fuehrt_der_Rueckverweis_zur_Seite_nicht_gefunden_nie_zu_Titel_oder_Inhalt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"), 201, "B", false, 1));
        var neu = Guid.Parse(AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen")
            .GetProperty("id").GetString()!);
        await using var seite = await fall.WennMiDasFensterOeffnetAsync(neu);
        var fenster = seite.Aufgabenfenster;
        await fenster.ZeigtRueckverweisAsync("entwicklung#2", "Rechnung prüfen");

        await fall.GegebenDieAufgabeIstVomBoardGenommenAsync(fall.Rechnung, "entwicklung");
        await fenster.FolgeDemRueckverweisPerTastaturAsync();

        await fenster.WartetAufAdresseMitEndeAsync($"/aufgabe/{fall.Rechnung}");
        await fenster.ZeigtZustandAsync("Aufgabe nicht gefunden");
        await fenster.ZeigtKeinenRueckverweisAsync();
    }

    private static async Task Assertions_Eintrag(Teilaufgabenabschnitt liste, string text) => await liste.FokusIstAsync("ausgliedern@" + text);

    private static Guid NeueAufgabe(string? verweis)
    {
        var treffer = Regex.Match(verweis ?? "", "^#/board/entwicklung/aufgabe/([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$");
        Assert.That(treffer.Success, Is.True, "Verweis auf die neue Aufgabe: " + verweis);
        return Guid.Parse(treffer.Groups[1].Value);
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
