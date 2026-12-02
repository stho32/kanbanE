using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit #101 nach den Reviews: Abnahme-Proben des UX-Reviews (M1–M6) wörtlich als Browser-Tests, dazu die Proben des Code-Reviews
// für den Labels-Konflikt und das stille Wiederholen (Angriffsmatrix I0101 P5) und die Härtung „503 ohne Speichern beim getippten Datum“.
public sealed partial class FelderImBrowserTests
{
    private const string FaelligkeitKonflikt =
        "Die Fälligkeit wurde inzwischen geändert. Wenn du deine Wahl speicherst, ersetzt sie die neuere Fälligkeit. Aktuell gespeichert: ";
    private const string Geaendert = "Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.";
    private const string UnbestaetigtEntwurf = "Das Speichern konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.";
    private const string UnbestaetigtWahl = "Das Speichern konnte nicht bestätigt werden. Deine Auswahl bleibt sichtbar.";

    public enum Datumsweg
    {
        Enter,
        Speichernknopf,
        Kalendertag,
        Entfernen
    }

    private static IEnumerable<Datumsweg> Datumswege() => Enum.GetValues<Datumsweg>();

    // UX M1: der Datumsentwurf hält Ausgangswert und Stand seines Beginns; eine fremde Fälligkeit wird nie still überschrieben.
    [TestCaseSource(nameof(Datumswege))]
    public async Task UX_M1_Wenn_sa_die_Faelligkeit_aendert_waehrend_mi_ein_Datum_entwirft_dann_Hinweis_und_Konfliktwahl_und_sa_bleibt_bis_zur_Zustimmung(Datumsweg weg)
    {
        await using var fall = await GegebenAsync();
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { faellig = "2026-12-10" });
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Do 10.12.2026");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        if (weg is Datumsweg.Enter or Datumsweg.Speichernknopf)
        {
            await felder.SchreibeDatumAsync("24.12.2026");
        }
        else
        {
            await felder.OeffneDasDatumAsync();
        }

        seite.VergissApiAnfragen();

        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { faellig = "2026-12-20" });
        await felder.ZeigtStatusAsync("faellig", Geaendert);
        await felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "So 20.12.2026");
        switch (weg)
        {
            case Datumsweg.Enter:
                Assert.That(await felder.DatumsfeldwertAsync(), Is.EqualTo("24.12.2026"), "der Entwurf bleibt Zeichen für Zeichen");
                await felder.DrueckeAsync("Enter");
                break;
            case Datumsweg.Speichernknopf:
                await felder.KlickeAsync("Speichern");
                break;
            case Datumsweg.Kalendertag:
                await felder.WaehleImKalenderAsync("Do 24.12.2026");
                break;
            default:
                await felder.KlickeAsync("Fälligkeit entfernen");
                break;
        }

        await felder.ZeigtMeldungAsync("faellig", FaelligkeitKonflikt + "So 20.12.2026");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith("3|Login reparieren|<keine>|<keine>|2026-12-20|"),
            "sa bleibt bis zur Zustimmung gespeichert");
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(1), "kein stilles Wiederholen über einen fremden Wert");

        await felder.KlickeAsync("Meine Wahl speichern");

        await felder.ZeigtStatusAsync("faellig", "Fälligkeit gespeichert.");
        var erwartet = weg == Datumsweg.Entfernen ? "<keine>" : "2026-12-24";
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith($"4|Login reparieren|<keine>|<keine>|{erwartet}|"),
            "erst die ausdrückliche Zustimmung ersetzt");
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(2));
    }

    // UX M2 (Titel) und Code-Review (Labels-Konflikt, Mutant „sindGleicheListen immer wahr“): Enter im Feld umgeht die Konfliktwahl nie.
    [TestCase("titel")]
    [TestCase("labels")]
    public async Task UX_M2_Wenn_ein_Konflikt_steht_dann_sendet_Enter_im_Feld_nichts_und_erst_Meine_Fassung_speichern_ersetzt(string feld)
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        seite.VergissApiAnfragen();

        if (feld == "titel")
        {
            await felder.WaehleDenTitelstiftAsync();
            await felder.SchreibeTitelAsync("Wieder mi");
            await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = "Von sa" });
            await felder.DrueckeAsync("Enter");
            await felder.ZeigtTitelmeldungAsync(
                "Der Titel wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Titel. Aktuell gespeichert: Von sa");
            await felder.TitelknoepfeHeissenAsync("Neu laden", "Meine Fassung speichern");
            await felder.FokusLiegtImTitelfeldAsync();
        }
        else
        {
            await felder.SchreibeLabelsAsync("von-mi");
            await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { labels = new[] { "von-sa" } });
            await felder.DrueckeAsync("Enter");
            await felder.ZeigtMeldungAsync("labels",
                "Die Labels wurden inzwischen geändert. Wenn du deine Fassung speicherst, ersetzen sie die neueren Labels. Aktuell gespeichert: von-sa");
            await felder.LabelknoepfeHeissenAsync("Neu laden", "Meine Fassung speichern");
            Assert.That(await felder.LabelfeldwertAsync(), Is.EqualTo("von-mi"), "der Entwurf bleibt");
        }

        await felder.DrueckeAsync("Enter");
        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(1), "Enter im Feld sendet im Konflikt nichts");
        var vonSa = feld == "titel" ? "2|Von sa|<keine>|<keine>|" : "2|Login reparieren|<keine>|von-sa|";
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith(vonSa), "der fremde Wert bleibt bis zur ausdrücklichen Aktion");

        if (feld == "titel")
        {
            await felder.KlickeImKopfAsync("Meine Fassung speichern");
            await felder.ZeigtTitelstatusAsync("Titel gespeichert.");
        }
        else
        {
            await felder.KlickeAsync("Meine Fassung speichern");
            await felder.ZeigtStatusAsync("labels", "Labels gespeichert.");
        }

        var vonMi = feld == "titel" ? "3|Wieder mi|<keine>|<keine>|" : "3|Login reparieren|<keine>|von-mi|";
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith(vonMi));
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(2));
    }

    // UX M3: gesperrt wird über aria-disabled, der Fokus bleibt am Knopf im Fenster (Muster #21/#102), nie auf BODY.
    [Test]
    public async Task UX_M3_Wenn_mi_Speichern_beim_Titel_anklickt_dann_bleibt_der_Fokus_waehrend_des_Sendens_am_Knopf_im_Fenster()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.VerzoegereDasSpeichernAsync(2000);

        await felder.WaehleDenTitelstiftAsync();
        await felder.SchreibeTitelAsync("Langsam");
        seite.VergissApiAnfragen();
        await felder.KlickeTitelSpeichernAsync();
        await felder.ZeigtTitelstatusAsync("Titel wird gespeichert …");
        await seite.WarteEinenZeichenschrittAsync();
        await seite.WarteEinenZeichenschrittAsync();
        var waehrendDesSendens = await felder.FokusAsync();
        await felder.ZeigtTitelstatusAsync("Titel gespeichert.");

        Assert.That(waehrendDesSendens, Does.StartWith("button:Speichert …").And.Not.Contains("(außerhalb)"), "Fokus im Fenster am gesperrten Knopf, nicht BODY");
        await felder.FokusLiegtAufDemTitelstiftAsync();
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(1));
    }

    [Test]
    public async Task UX_M3_Wenn_mi_Speichern_bei_den_Labels_per_Enter_ausloest_dann_bleibt_der_Fokus_sichtbar_am_Knopf_und_Enter_und_Esc_wirken_nicht()
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.VerzoegereDasSpeichernAsync(2000);

        await felder.SchreibeLabelsAsync("ui");
        await felder.DrueckeAsync("Tab");
        await felder.DrueckeAsync("Tab");
        Assert.That(await felder.FokusAsync(), Is.EqualTo("button:Speichern"), "Positivkontrolle: Tab erreicht Speichern");
        seite.VergissApiAnfragen();
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtStatusAsync("labels", "Labels werden gespeichert …");
        await seite.WarteEinenZeichenschrittAsync();
        var waehrendDesSendens = await felder.FokusAsync();
        await felder.DrueckeAsync("Enter");
        await felder.DrueckeAsync("Escape");
        var nachEnterUndEsc = await felder.FokusAsync();
        await felder.ZeigtStatusAsync("labels", "Labels gespeichert.");

        Assert.That(waehrendDesSendens, Is.EqualTo("button:Speichert …"), "sichtbarer Fokus im Fenster, nicht BODY");
        Assert.That(nachEnterUndEsc, Is.EqualTo("button:Speichert …"));
        Assert.That(await felder.FokusAsync(), Is.EqualTo("button:Labels bearbeiten"));
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(1), "der gesperrte Knopf sendet nicht noch einmal");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain("|ui|"));
    }

    // UX M4: solange eine Wahl gespeichert wird, öffnet kein zweiter Datumseditor und es geht kein weiterer PATCH hinaus.
    [TestCase("faellig")]
    [TestCase("klasse")]
    public async Task UX_M4_Wenn_eine_Wahl_gespeichert_wird_dann_oeffnet_kein_zweiter_Datumseditor_und_kein_weiterer_PATCH(string laufend)
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.VerzoegereDasSpeichernAsync(2000);
        seite.VergissApiAnfragen();

        if (laufend == "faellig")
        {
            await felder.SchreibeDatumAsync("26.12.2026");
            await felder.DrueckeAsync("Enter");
            await felder.ZeigtStatusAsync("faellig", "Fälligkeit wird gespeichert …");
        }
        else
        {
            await felder.WaehleAsync("klasse", "Funktion");
            await felder.ZeigtStatusAsync("klasse", "Klasse wird gespeichert …");
        }

        await felder.DatumsknopfIstGesperrtAsync();
        await felder.KlickeDenDatumsknopfTrotzSperreAsync();
        await felder.DatumseditorIstZuAsync();

        if (laufend == "faellig")
        {
            await felder.ZeigtStatusAsync("faellig", "Fälligkeit gespeichert.");
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain("|2026-12-26|"));
        }
        else
        {
            await felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain("|feature|"));
        }

        await felder.DatumseditorIstZuAsync();
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(1), "genau die eine Wahl");
    }

    public enum Fokusfall
    {
        KlasseMitLabelentwurf,
        KlasseOhneEntwurf,
        SpalteOhneEntwurf
    }

    private static IEnumerable<Fokusfall> Fokusfaelle() => Enum.GetValues<Fokusfall>();

    // UX M5: eine fremde Änderung zeichnet neu; der Fokus bleibt über den Inhaltsschlüssel (Wert der Option) auf der Option der offenen Auswahl.
    [TestCaseSource(nameof(Fokusfaelle))]
    public async Task UX_M5_Wenn_eine_fremde_Aenderung_eintrifft_dann_bleibt_der_Fokus_auf_der_Option_der_offenen_Auswahl(Fokusfall fokusfall)
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        if (fokusfall == Fokusfall.KlasseMitLabelentwurf)
        {
            await felder.SchreibeLabelsAsync("entwurf");
        }

        var (feld, eintrag) = fokusfall == Fokusfall.SpalteOhneEntwurf ? ("spalte", "Zu erledigen") : ("klasse", "Fehler");
        await felder.FokussiereDenEintragAsync(feld, eintrag);
        Assert.That(await felder.FokusAsync(), Is.EqualTo("option:" + eintrag), "Positivkontrolle vor der fremden Änderung");

        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = "Von sa" });
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Von sa");
        await seite.WarteEinenZeichenschrittAsync();

        Assert.That(await felder.FokusAsync(), Is.EqualTo("option:" + eintrag), "der Fokus bleibt sichtbar auf derselben Option");
        await felder.DrueckeAsync("Enter");
        if (feld == "klasse")
        {
            await felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain("|bug|"));
        }
        else
        {
            await felder.ZeigtStatusAsync("spalte", "„Von sa“ liegt jetzt in „Zu erledigen“ an Platz 1.");
        }
    }

    // UX M6: ein getippter Datumstext hat eine sichtbare Bestätigung, die per Tippen speichert (Touch, schmal).
    [TestCase(360)]
    [TestCase(320)]
    public async Task UX_M6_Wenn_mi_per_Touch_einen_Datumstext_eingibt_dann_speichert_ihn_das_Tippen_auf_Speichern(int breite)
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiPerTouchImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
        await seite.Aufgabenfenster.SetzeBreiteAsync(breite);
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        seite.VergissApiAnfragen();

        await felder.TippeEinDatumAsync("24.12.2026");
        Assert.That(await felder.ScrolltDasFensterWaagerechtAsync(), Is.False, "der Knopf steht ohne waagerechtes Scrollen");
        await felder.TippeAsync("faellig", "Speichern");

        await felder.ZeigtStatusAsync("faellig", "Fälligkeit gespeichert.");
        await felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Do 24.12.2026");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain("|2026-12-24|"));
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(1));
    }

    // Angriffsmatrix I0101 P5 (Code-Review, Mutant „stilles Wiederholen ohne Zähler“): antwortet der Server immer 409 bei unverändertem
    // Feld, wiederholt das Fenster genau einmal still und meldet dann — nie eine Schleife.
    [TestCase("titel")]
    [TestCase("labels")]
    [TestCase("klasse")]
    [TestCase("faellig")]
    public async Task P5_Wenn_der_Server_immer_409_antwortet_dann_wiederholt_das_Fenster_genau_einmal_still_und_meldet(string feld)
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.BeantworteDasSpeichernMitAsync(409, """{"fehler":"aufgabe.veraltet"}""");
        seite.VergissApiAnfragen();

        switch (feld)
        {
            case "titel":
                await felder.WaehleDenTitelstiftAsync();
                await felder.SchreibeTitelAsync("Immer veraltet");
                await felder.DrueckeAsync("Enter");
                await felder.ZeigtTitelmeldungAsync(UnbestaetigtEntwurf);
                break;
            case "labels":
                await felder.SchreibeLabelsAsync("immer");
                await felder.DrueckeAsync("Enter");
                await felder.ZeigtMeldungAsync("labels", UnbestaetigtEntwurf);
                break;
            case "klasse":
                await felder.WaehleAsync("klasse", "Funktion");
                await felder.ZeigtMeldungAsync("klasse", UnbestaetigtWahl);
                break;
            default:
                await felder.SchreibeDatumAsync("24.12.2026");
                await felder.DrueckeAsync("Enter");
                await felder.ZeigtMeldungAsync("faellig", UnbestaetigtEntwurf);
                break;
        }

        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(2), "einmal gesendet, einmal still wiederholt");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo("1|Login reparieren|<keine>|<keine>|<keine>|0"));
    }

    // Härtung (UX-Review): endet das Speichern eines getippten Datums unbestätigt, bleibt der Text im Feld mit der Meldung des Entwurfs.
    [TestCase(503)]
    [TestCase(0)]
    public async Task Wenn_das_Speichern_eines_getippten_Datums_unbestaetigt_endet_dann_bleibt_der_Text_im_Feld_und_Enter_sendet_erneut(int status)
    {
        await using var fall = await GegebenAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var felder = seite.Felder;
        await felder.IstGeladenAsync();
        await felder.BeantworteDasSpeichernMitAsync(status, "{}");
        seite.VergissApiAnfragen();

        await felder.SchreibeDatumAsync("24.12.2026");
        await felder.DrueckeAsync("Enter");

        await felder.ZeigtMeldungAsync("faellig", UnbestaetigtEntwurf);
        Assert.That(await felder.DatumsfeldwertAsync(), Is.EqualTo("24.12.2026"), "der getippte Text bleibt");
        await felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Keine Fälligkeit");
        await felder.HebeUmleitungenAufAsync();
        await felder.DrueckeAsync("Enter");
        await felder.ZeigtStatusAsync("faellig", "Fälligkeit gespeichert.");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain("|2026-12-24|"));
        Assert.That(seite.ApiAnfragen.Count(Felderabschnitt.IstPatch), Is.EqualTo(2));
    }
}
