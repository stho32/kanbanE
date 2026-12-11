using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00045 K5 und K6 im Browser: Hot Path (Felder setzen, Spalte wählen, Karte ohne Neuladen) und Browser-Eigenes (Tastatur, Fokus,
// Sendesperre, Konflikt, Rückfrage, Fremdtext); Zeilen der Angriffsmatrix I0101 und Punkte der Prüfliste Oberfläche im Namen.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed partial class FelderImBrowserTests
{
    private const string Markup = "<img src=x onerror=\"window.__x=1\">";

    [Test]
    public async Task K5_G1_Wenn_mi_Titel_Klasse_Label_Faelligkeit_und_Spalte_setzt_dann_je_Feld_eine_Anfrage_und_die_Karte_folgt_ohne_Neuladen()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Keine Fälligkeit");
        seite.VergissApiAnfragen();

        await felder.WaehleDenTitelstiftAsync();
        await felder.FokusLiegtImTitelfeldAsync();
        await felder.SchreibeTitelAsync("Login absichern");
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtTitelstatusAsync("Titel gespeichert.");
        await felder.FokusLiegtAufDemTitelstiftAsync();
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login absichern");
        await seite.Boardsicht.ZeigtKartenAsync(1, "Login absichern");
        await felder.WaehleAsync("klasse", "Fehler");
        await felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
        await felder.SchreibeLabelsAsync("ui\n" + Markup);
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtStatusAsync("labels", "Labels gespeichert.");
        await felder.SchreibeDatumAsync("24.12.2026");
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtStatusAsync("faellig", "Fälligkeit gespeichert.");
        await felder.DatumsknopfHeisstAsync("Datum ändern");
        await felder.WaehleAsync("spalte", "Zu erledigen");
        await felder.ZeigtStatusAsync("spalte", "„Login absichern“ liegt jetzt in „Zu erledigen“ an Platz 1.");

        await felder.ZeigtAsync("Zu erledigen", "Fehler", ["ui", Markup], "Do 24.12.2026");
        Assert.That(await felder.KlassenfarbeAsync(), Is.EqualTo("var(--kd-c-red-line)"), "die Farbe von bug aus der Palette");
        await seite.Boardsicht.ZeigtKartenAsync(0, "Login absichern", "Rechnung prüfen");
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(4), "je Feld genau eine Änderung");
        Assert.That(seite.ApiAnfragen.Where(Felderabschnitt.IstBewegen), Is.EqualTo(new[] { "POST /api/boards/entwicklung/bewegen" }));
        Assert.That(await fall.SpaltenwechselVonAsync(fall.Login), Does.StartWith("1|"), "genau ein Spaltenwechsel");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo($"5|Login absichern|bug|ui,{Markup}|2026-12-24|4"), "das Bewegen zählt keinen Stand");
        Assert.That(await seite.Aufgabenfenster.SkriptLiefAsync(), Is.False);
        Assert.That(await felder.ElementeImFensterAsync("img"), Is.Zero, "das Label steht als Text");
        Assert.That(seite.Konsolenfehler, Is.Empty);

        await using var nachNeuladen = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await nachNeuladen.Felder.ZeigtAsync("Zu erledigen", "Fehler", ["ui", Markup], "Do 24.12.2026");
        await using var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await jb.Felder.ZeigtAsync("Zu erledigen", "Fehler", ["ui", Markup], "Do 24.12.2026");
        await jb.Felder.ZeigtKeineBedienelementeAsync();
    }

    [Test]
    public async Task K6_Wenn_mi_Esc_drueckt_oder_einen_leeren_Titel_sendet_dann_nichts_gesendet_bzw_Meldung_am_Feld_und_das_zweite_Esc_schliesst()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        seite.VergissApiAnfragen();

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("Entwurf");
        await felder.DrueckeAsync("Escape");
        await felder.TiteleditorIstZuAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await felder.FokusLiegtAufDemTitelstiftAsync();
        Assert.That(seite.ApiAnfragen.Where(Felderabschnitt.IstPatch), Is.Empty, "Esc sendet nichts");

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("");
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtTitelmeldungAsync("Der Titel braucht 1 bis 200 Zeichen und darf keine Steuer- oder Richtungszeichen enthalten.");
        await felder.TitelfeldIstUngueltigAsync();
        await felder.FokusLiegtImTitelfeldAsync();
        Assert.That(await felder.TitelfeldwertAsync(), Is.Empty, "die leere Eingabe bleibt stehen");
        await felder.DrueckeAsync("Escape");
        await felder.TiteleditorIstZuAsync();
        await felder.DrueckeAsync("Escape");
        await seite.Aufgabenfenster.IstZuAsync();
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo("1|Login reparieren|<keine>|<keine>|<keine>|0"));
    }

    [Test]
    public async Task K6_G4_Wenn_der_Server_2_s_braucht_dann_senden_zweimal_Enter_und_Doppelklick_einen_PATCH_und_nach_dem_Schliessen_zeichnet_die_spaete_Antwort_nichts()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.VerzoegereDasSpeichernAsync(2000);
        seite.VergissApiAnfragen();

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("Langsam");
        await felder.DrueckeAsync("Enter");
        await felder.DrueckeAsync("Enter");
        await felder.TitelfeldIstGesperrtAsync();
        await felder.DoppelklickeTitelSpeichernAsync();
        await felder.TitelknoepfeHeissenAsync("Verwerfen", "Speichert …");
        await felder.ZeigtTitelstatusAsync("Titel wird gespeichert …");
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Langsam");
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(1));

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("Spät");
        var spaeteAntwort = felder.WarteAufDieAntwortDesSpeichernsAsync();
        await felder.DrueckeAsync("Enter");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await seite.Aufgabenfenster.IstZuAsync();
        await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Rechnung)[1..]);
        await seite.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await spaeteAntwort;
        await seite.WarteEinenZeichenschrittAsync();
        await seite.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await felder.TiteleditorIstZuAsync();
    }

    [Test]
    public async Task K6_P4_Wenn_der_Superadmin_ein_anderes_Feld_aendert_dann_speichert_Enter_still_nach_dem_409_und_beim_selben_Feld_kommt_die_Konfliktwahl()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("Von mi");
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { labels = new[] { "von-sa" } });
        await felder.ZeigtAsync("In Arbeit", "Keine Klasse", ["von-sa"], "Keine Fälligkeit");
        Assert.That(await felder.TitelfeldwertAsync(), Is.EqualTo("Von mi"), "der Entwurf bleibt Zeichen für Zeichen");
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtTitelstatusAsync("Titel gespeichert.");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith("3|Von mi|<keine>|von-sa|"), "1 → 2 durch sa → 409 → still mit 2 → 3");

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("Wieder mi");
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = "Von sa" });
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtTitelmeldungAsync("Der Titel wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Titel. Aktuell gespeichert: Von sa");
        await felder.TitelknoepfeHeissenAsync("Neu laden", "Meine Fassung speichern");
        Assert.That(await felder.TitelfeldwertAsync(), Is.EqualTo("Wieder mi"));
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith("4|Von sa|"), "kein zweites PATCH ohne Klick");
        await felder.KlickeImKopfAsync("Neu laden");
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Von sa");
    }

    [Test]
    public async Task K6_Wenn_mi_mit_geaendertem_Titel_oder_Datumstext_das_Fenster_schliesst_dann_fragt_es_Entwurf_verwerfen()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("Entwurf");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await felder.ZeigtRueckfrageAsync();
        await felder.FokusLiegtAufAsync("Weiter bearbeiten");
        await felder.DrueckeAsync("Escape");
        await felder.FokusLiegtImTitelfeldAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await felder.DrueckeAsync("Escape");

        await felder.SchreibeDatumAsync("1.2.2026");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await felder.ZeigtRueckfrageAsync();
        await felder.KlickeAsync("Entwurf verwerfen");
        await seite.Aufgabenfenster.IstZuAsync();
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo("1|Login reparieren|<keine>|<keine>|<keine>|0"));
    }

    [Test]
    public async Task Wenn_mi_eine_Auswahl_mit_Pfeilen_durchlaeuft_und_Esc_drueckt_oder_ein_ungueltiges_Datum_bestaetigt_dann_wird_nichts_gesendet()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        seite.VergissApiAnfragen();

        await felder.OeffneAuswahlAsync("klasse");
        Assert.That(await felder.AuswahleintraegeAsync("klasse"), Is.EqualTo(new[] { "Keine Klasse – aktuell", "Fehler", "Funktion" }));
        await felder.DrueckeAsync("ArrowDown");
        await felder.DrueckeAsync("ArrowDown");
        await felder.DrueckeAsync("Escape");
        await felder.AuswahlIstZuAsync("klasse");
        await felder.FokusLiegtAufDerWahlAsync("klasse");
        await seite.Aufgabenfenster.IstOffenAsync();
        await felder.OeffneAuswahlAsync("klasse");
        await felder.DrueckeAsync("Enter");
        await felder.AuswahlIstZuAsync("klasse");
        await felder.SchreibeDatumAsync("31.2.2026");
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtMeldungAsync("faellig", "Gib ein gültiges Datum im Format TT.MM.JJJJ ein.");

        Assert.That(seite.ApiAnfragen.Where(Felderabschnitt.IstPatch), Is.Empty, "Pfeile, Esc, dieselbe Wahl und ein ungültiges Datum senden nie");
    }

    [TestCase(400, """{"fehler":"klasse.unbekannt"}""", "Diese Klasse ist nicht mehr wählbar. Wähle eine andere Klasse.")]
    [TestCase(403, """{"fehler":"recht.fehlt"}""", "Du darfst dieses Feld nicht mehr ändern.")]
    [TestCase(404, """{"fehler":"aufgabe.nicht-gefunden"}""", "Die Aufgabe ist nicht mehr verfügbar.")]
    [TestCase(500, "{}", "Das Speichern konnte nicht bestätigt werden. Deine Auswahl bleibt sichtbar.")]
    [TestCase(0, "", "Das Speichern konnte nicht bestätigt werden. Deine Auswahl bleibt sichtbar.")]
    public async Task Wenn_das_Speichern_der_Klasse_abgewiesen_wird_oder_ausfaellt_dann_Meldung_mit_Gewaehlt_und_Esc_kehrt_zurueck(int status, string koerper,
        string wortlaut)
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.BeantworteDasSpeichernMitAsync(status, koerper);

        await felder.WaehleAsync("klasse", "Funktion");

        await felder.ZeigtMeldungAsync("klasse", wortlaut);
        await felder.ZeigtGewaehltAsync("klasse", "Gewählt: Funktion");
        await felder.FokusLiegtAufDerWahlAsync("klasse");
        await felder.DrueckeAsync("Escape");
        await seite.Aufgabenfenster.IstOffenAsync();
        await felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Keine Fälligkeit");
    }

    [Test]
    public async Task Wenn_die_Antwort_ausfaellt_aber_die_Klasse_gespeichert_wurde_dann_liest_das_Fenster_nach_und_meldet_Erfolg()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.BeantworteDasSpeichernNachDemSpeichernMit503Async(() => fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = "feature" }));

        await felder.WaehleAsync("klasse", "Funktion");

        await felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
        await felder.ZeigtAsync("In Arbeit", "Funktion", [], "Keine Fälligkeit");
    }

    [Test]
    public async Task SP3_SP4_B5_Wenn_jb_Personal_bearbeitet_und_auf_Entwicklung_eingeladen_ist_dann_Felder_bearbeitbar_die_Spalte_nur_Text_und_gefaelschtes_Recht_hilft_nicht()
    {
        await using var fall = await GegebenAsync();
        await fall.GegebenJbBearbeitetPersonalAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await jb.Felder.IstGeladenAsync();

        await jb.Felder.TitelstiftIstDaAsync();
        await jb.Felder.SpalteIstNurTextAsync();
        Assert.That(await jb.Felder.AnderePlatzierungenAsync(), Is.EqualTo(new[] { "Personal: Zu erledigen" }));

        await using var nurEingeladen = await GegebenAsync();
        await using var jbOhneRecht = await nurEingeladen.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(nurEingeladen.Login), "board");
        var echt = await nurEingeladen.WennGelesenWirdAsync(await nurEingeladen.JbAsync(), nurEingeladen.Rechnung.ToString());
        await jbOhneRecht.Felder.FaelscheDasBearbeitungsrechtAsync(echt.Inhalt);
        await jbOhneRecht.OeffneHashAsync(AufgabeLesen.Fensteradresse(nurEingeladen.Rechnung)[1..]);
        await jbOhneRecht.Felder.IstGeladenAsync();
        await jbOhneRecht.Felder.WaehleDenTitelstiftAsync();
        await jbOhneRecht.Felder.SchreibeTitelAsync("Von jb");
        await jbOhneRecht.Felder.DrueckeAsync("Enter");
        await jbOhneRecht.Felder.ZeigtTitelmeldungAsync("Du darfst dieses Feld nicht mehr ändern.");
        Assert.That(await jbOhneRecht.Felder.TitelfeldwertAsync(), Is.EqualTo("Von jb"), "die Eingabe bleibt");
    }

    [TestCase(360)]
    [TestCase(320)]
    public async Task Wenn_das_Fenster_schmal_ist_dann_stehen_die_Felder_ohne_waagerechtes_Scrollen(int breite)
    {
        await using var fall = await GegebenAsync();
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new
        {
            klasse = "feature", labels = Enumerable.Range(1, 20).Select(nummer => new string('x', 50)).ToArray(), faellig = "2026-12-24"
        });
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await seite.Aufgabenfenster.SetzeBreiteAsync(breite);
        await seite.Felder.IstGeladenAsync();
        await seite.Felder.WaehleDenTitelstiftAsync();
        await seite.Felder.OeffneAuswahlAsync("klasse");

        Assert.That(await seite.Felder.ScrolltDasFensterWaagerechtAsync(), Is.False);
    }

    [TestCase("Bau", "personal")]
    [TestCase("Test", null)]
    public async Task Wenn_mi_die_Aufgabe_oeffnet_dann_zaehlt_das_Board_der_Fensteradresse_mit(string andererTitel, string? adresse)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenLoginLiegtAuchAufPersonalAsync();
        await fall.GegebenMiSiehtPersonalMitTitelAsync(andererTitel);
        await using var seite = await fall.WennMiDasFensterOeffnetAsync(fall.Login);

        await seite.Felder.IstGeladenAsync();

        await seite.Felder.ZeigtAnderePlatzierungAsync(andererTitel, "Zu erledigen", adresse);
    }

    private static async Task<AufgabeLesen> GegebenAsync()
    {
        var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        try
        {
            await fall.GegebenLoginLiegtAuchAufPersonalAsync();
            await fall.GegebenDieVorgabeBugUndFeatureAsync();
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }
}
