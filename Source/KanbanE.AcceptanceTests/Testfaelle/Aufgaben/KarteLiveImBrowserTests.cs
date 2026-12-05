using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KarteLiveImBrowserTests
{
    // „Rot → Grün, Grün → Rot und Rot → keine Klasse, mit und ohne Titelentwurf.
    // Nach dem Live-Nachlesen müssen Kopf, Felder und Karte ohne F5 übereinstimmen.“
    [TestCase(false)]
    [TestCase(true)]
    [CancelAfter(120_000)]
    public async Task K1_Wenn_eine_zweite_Sitzung_die_Klasse_wechselt_dann_folgt_auch_die_Karte(bool mitTitelentwurf)
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.LiveKarte.ZeigtKlasseWieImFensterAsync(fall.Login, "Fehler");
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();

        foreach (var (schluessel, bezeichnung) in new (string?, string?)[] { ("feature", "Funktion"), ("bug", "Fehler"), (null, null) })
        {
            if (mitTitelentwurf)
            {
                await mi.Felder.WaehleDenTitelstiftAsync();
                await mi.Felder.SchreibeTitelAsync("Login absichern");
            }

            await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = schluessel });
            if (bezeichnung is null)
            {
                await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();
                await mi.Felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Keine Fälligkeit");
            }
            else
            {
                await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync(bezeichnung);
                await mi.Felder.ZeigtAsync("In Arbeit", bezeichnung, [], "Keine Fälligkeit");
            }

            await mi.LiveKarte.ZeigtKlasseWieImFensterAsync(fall.Login, bezeichnung);
            if (mitTitelentwurf)
            {
                Assert.That(await mi.Felder.TitelfeldwertAsync(), Is.EqualTo("Login absichern"));
                await mi.Felder.FokusLiegtImTitelfeldAsync();
                await mi.Felder.KlickeImKopfAsync("Verwerfen");
            }

            await mi.Aufgabenfenster.KlickeSchliessenAsync();
            await mi.LiveKarte.IstFokussiertAsync(fall.Login);
            await mi.LiveKarte.ZeigtKartenklasseAsync(fall.Login, bezeichnung);
            if (bezeichnung is not null)
            {
                await mi.Boardsicht.OeffneKarteAsync(fall.Login);
                await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync(bezeichnung);
            }
        }

        await mi.LiveKarte.LadeNeuAsync();
        await mi.LiveKarte.ZeigtKartenklasseAsync(fall.Login, null);
    }

    [Test]
    [CancelAfter(120_000)]
    public async Task K2_Wenn_ein_Agent_Kartenfelder_aendert_dann_liest_nur_das_betroffene_Board_nach()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await using var ka = await fall.GegebenKaAufPersonalImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        await ka.Boardinfo.BlendeEinAsync();
        await ka.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);
        var lesungenAufPersonal = ka.Boardsicht.ZaehleSpaltenlesungen("personal");
        await jb.LiveKarte.FokussiereAsync(fall.Login);
        var ansage = await jb.LiveKarte.AnsageAsync();

        await fall.WennDerAgentDieFelderSetztAsync(st, new { klasse = "feature" });
        await jb.LiveKarte.KartenlinkHeisstAsync(fall.Login, "#1 Login reparieren, Klasse: Funktion");
        await fall.WennDerAgentDieFelderSetztAsync(st, new { titel = "Login absichern" });
        await jb.LiveKarte.KartenlinkHeisstAsync(fall.Login, "#1 Login absichern, Klasse: Funktion");
        await fall.WennDerAgentDieFelderSetztAsync(st, new { labels = new[] { "ui" } });
        await jb.LiveKarte.ZeigtMetadatumAsync(fall.Login, "ui");
        await fall.WennDerAgentDieFelderSetztAsync(st, new { faellig = "2026-12-24" });
        await jb.LiveKarte.ZeigtMetadatumAsync(fall.Login, "24.12.2026");
        await fall.WennDerAgentDieHerkunftSetztAsync(st);
        await jb.LiveKarte.ZeigtMetadatumAsync(fall.Login, "kd:I0007");
        await fall.WennDerAgentDasSignalSetztAsync(st);
        await jb.LiveKarte.ZeigtSignalAsync(fall.Login, "Ich habe Fragen");

        await fall.WennInfoAufPersonalErscheintAsync();
        await ka.Boardinfo.ZeigtTextAsync("Kontrolle auf Personal");
        Assert.That(lesungenAufPersonal(), Is.Zero);
        await jb.LiveKarte.IstFokussiertAsync(fall.Login);
        Assert.That(await jb.LiveKarte.AnsageAsync(), Is.EqualTo(ansage));
    }

    [TestCase(3)]
    [TestCase(10)]
    [CancelAfter(120_000)]
    public async Task K3_Wenn_Weckrufe_waehrend_einer_Lesung_ankommen_dann_folgt_genau_eine_Lesung(int weckrufe)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var zaehler = jb.LiveKarte.ZaehleLesungen();
        var lesungen = await jb.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = "Zwischenstand" });
            await lesungen.WarteAufAsync(1);
            for (var nummer = 1; nummer <= weckrufe; nummer++)
            {
                await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = $"Login {nummer}" });
            }

            await jb.LiveKarte.WarteAufWeckrufeAsync(weckrufe + 1);
            Assert.That(zaehler(), Has.Length.EqualTo(1));
            await lesungen.GibFreiAsync(0);
            await lesungen.WarteAufAsync(2);
            await lesungen.GibFreiAsync(1);
            await jb.LiveKarte.KartenlinkHeisstAsync(fall.Login, $"#1 Login {weckrufe}");
            Assert.That(zaehler(), Has.Length.EqualTo(2));
            Assert.That(await jb.LiveKarte.AnzahlStroemeAsync(), Is.EqualTo(1));
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    [Test]
    [CancelAfter(120_000)]
    public async Task B0833_Wenn_eine_Meldung_ungueltig_oder_in_einer_alten_Sicht_ankommt_dann_liest_nur_die_gueltige_nach()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var sa = await fall.GegebenSuperadminImBrowserAsync();
        await sa.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await sa.Boardsicht.OeffneKarteAsync(fall.Rechnung);
        await sa.Felder.ZeigtAsync("Zu erledigen", "Keine Klasse", [], "Keine Fälligkeit");
        var leseSpalte = sa.LiveKarte.ZaehleLesungen();
        var leseFenster = sa.LiveKarte.ZaehleAufgabenlesungen(fall.Rechnung);

        foreach (var ungueltig in new[] { "kein JSON", "{}", "null", """{"aufgabe":"keine Kennung"}""" })
        {
            await sa.LiveKarte.SendeWeckrufAsync(0, ungueltig);
        }

        Assert.That(leseSpalte(), Is.Empty);
        Assert.That(leseFenster(), Is.Zero);
        Assert.That(sa.Konsolenfehler, Is.Empty);

        await sa.OeffneHashAsync($"#/board/personal/aufgabe/{fall.Rechnung}");
        await sa.Boardsicht.AdresseEndetAufAsync($"/board/personal/aufgabe/{fall.Rechnung}");
        await sa.Felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Keine Fälligkeit");
        await sa.LiveKarte.WarteAufStromzahlAsync(2);
        var fensterlesungenNachWechsel = leseFenster();
        await sa.LiveKarte.MeldeAufgabeAsync(0, fall.Rechnung);
        Assert.That(leseSpalte(), Is.Empty);
        Assert.That(leseFenster(), Is.EqualTo(fensterlesungenNachWechsel));

        var spaltenantwort = sa.LiveKarte.WarteAufSpaltenantwortAsync("personal");
        var fensterantwort = sa.Boardsicht.BeobachteDasNachlesenDerAufgabeAsync(fall.Rechnung);
        await sa.LiveKarte.MeldeAufgabeAsync(1, fall.Rechnung);
        await Task.WhenAll(spaltenantwort, fensterantwort);
        Assert.That(leseSpalte(), Has.Length.EqualTo(1));
        Assert.That(leseFenster(), Is.EqualTo(fensterlesungenNachWechsel + 1));
        Assert.That(await sa.LiveKarte.AnzahlStroemeAsync(), Is.EqualTo(2), "je Sicht genau ein Strom");
    }

    [Test]
    [CancelAfter(120_000)]
    public async Task B0834_Wenn_eine_Kennung_nicht_geladen_ist_dann_wird_nur_fuer_sichtbare_Karten_gelesen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var ersteKarteAufDerSeite = await fall.GegebenFuenfzigNeuereAufgabenAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var leseSpalte = jb.LiveKarte.ZaehleLesungen();

        await jb.LiveKarte.KarteWirdNichtAngezeigtAsync(fall.Login);
        await jb.LiveKarte.MeldeAufgabeAsync(0, fall.Gehalt);
        await jb.LiveKarte.MeldeAufgabeAsync(0, fall.Login);
        Assert.That(leseSpalte(), Is.Empty);
        var zuErledigen = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var inArbeit = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var erste = jb.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", zuErledigen);
        var zweite = jb.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", inArbeit);
        await jb.LiveKarte.MeldeAufgabeAsync(0, fall.Rechnung);
        await jb.LiveKarte.MeldeAufgabeAsync(0, ersteKarteAufDerSeite);
        await Task.WhenAll(erste, zweite);
        Assert.That(leseSpalte(), Is.EquivalentTo(new[] { new Uri((await erste).Url).AbsolutePath, new Uri((await zweite).Url).AbsolutePath }));
    }

    [TestCase(false)]
    [TestCase(true)]
    [CancelAfter(120_000)]
    public async Task B0834_Wenn_ein_eigener_Zug_offen_ist_dann_wird_die_projizierte_Spalte_gelesen(bool schonGespeichert)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var ziel = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var lesungen = mi.LiveKarte.ZaehleLesungen();
        var zug = await mi.LiveKarte.HalteDenNaechstenZugAnAsync();
        try
        {
            await mi.LiveKarte.ZieheInSpalteAsync(fall.Rechnung, ziel);
            await zug.Angefragt.WaitAsync(TimeSpan.FromSeconds(10));
            await mi.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen", "Login reparieren");

            var davor = 0;
            if (schonGespeichert)
            {
                // Der fremde Zug meldet sich selbst (R00086 F0023): seine Lesungen von Quell- und Zielspalte sind hier nicht der Gegenstand.
                var quelle = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", await fall.SpalteAsync("entwicklung", "Zu erledigen"));
                var nachZug = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", ziel);
                await fall.GegebenRechnungIstAufDemServerVerschobenAsync(ziel);
                await Task.WhenAll(quelle, nachZug);
                await mi.WarteEinenZeichenschrittAsync();
                davor = lesungen().Length;
            }

            var antwort = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung", ziel);
            await fall.WennDerSuperadminDieFelderSetztAsync(fall.Rechnung, new { titel = "Rechnung freigeben" });
            var gelesen = await antwort;
            Assert.That(lesungen().Skip(davor), Is.EqualTo(new[] { new Uri(gelesen.Url).AbsolutePath }));
            if (schonGespeichert)
            {
                await mi.Boardsicht.ZeigtKartenAsync(1, "Rechnung freigeben", "Login reparieren");
                await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "2"), ("Erledigt", "0"));
            }
        }
        finally
        {
            zug.Freigeben();
        }

        await mi.LiveKarte.KartenlinkHeisstAsync(fall.Rechnung, "#2 Rechnung freigeben");
    }

    [Test]
    [CancelAfter(120_000)]
    public async Task B0835_Wenn_eine_Karte_gehalten_wird_dann_zeichnet_die_Sicht_erst_nach_dem_Loslassen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.LiveKarte.GreifeKarteAsync(fall.Rechnung);

        var antwort = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung");
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = "Login absichern" });
        await antwort;
        await mi.WarteEinenZeichenschrittAsync();
        await mi.LiveKarte.KartenlinkHeisstAsync(fall.Login, "#1 Login reparieren");
        await mi.LiveKarte.KarteWirdGehaltenAsync();

        await mi.LiveKarte.BrichZugAbAsync();
        await mi.LiveKarte.KartenlinkHeisstAsync(fall.Login, "#1 Login absichern");
    }

    [Test]
    [CancelAfter(120_000)]
    public async Task B0835_Wenn_eine_Liveantwort_erst_nach_Boardwechsel_ankommt_dann_bleibt_die_neue_Sicht_unberuehrt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var sa = await fall.GegebenSuperadminImBrowserAsync();
        await sa.Beschreibung.WarteBisDerStromOffenIstAsync();
        var lesungen = sa.LiveKarte.ZaehleLesungen();
        var gehalten = await sa.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            await fall.WennDerSuperadminDieFelderSetztAsync(fall.Rechnung, new { titel = "Rechnung freigeben" });
            await gehalten.WarteAufAsync(1);
            await sa.OeffneHashAsync("#/board/personal");
            await sa.Boardsicht.ZeigtKartenAsync(1, "Rechnung freigeben");
            await gehalten.GibFreiAsync(0);
            await sa.WarteEinenZeichenschrittAsync();
            await sa.Boardsicht.ZeigtKartenAsync(0, "Gehalt prüfen");
            await sa.Boardsicht.ZeigtKartenAsync(1, "Rechnung freigeben");
            await sa.Boardsicht.AdresseEndetAufAsync("/board/personal");
            Assert.That(lesungen(), Has.Length.EqualTo(1));
        }
        finally
        {
            gehalten.GibAllesFrei();
        }
    }

    [TestCase("klasse")]
    [TestCase("labels")]
    [TestCase("faellig")]
    [CancelAfter(120_000)]
    public async Task B0630_Wenn_mi_selbst_speichert_dann_bleiben_die_Lesungen_mit_echtem_Strom_begrenzt(string feld)
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Felder.IstGeladenAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var zaehler = mi.LiveKarte.ZaehleLesungen();
        var antwort = mi.LiveKarte.WarteAufSpaltenantwortAsync("entwicklung");

        await SpeichereUndPruefeEigenesFeldAsync(mi, fall.Login, feld);
        await mi.LiveKarte.WarteAufWeckrufeAsync(1);
        await antwort;
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(zaehler().Length, Is.InRange(1, 2));
    }

    // „Klasse speichern, 200 und Strommeldung in beiden Reihenfolgen zustellen, identische Leseantworten getrennt freigeben.
    // Erwartet: höchstens zwei GETs, aber nur eine DOM-Ersetzung.“
    [TestCase(false)]
    [TestCase(true)]
    [CancelAfter(120_000)]
    public async Task B1_Wenn_mi_selbst_die_Klasse_speichert_dann_ersetzt_derselbe_Stand_die_Bahn_nur_einmal(bool stromVorAntwort)
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Felder.IstGeladenAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var spalte = await fall.SpalteAsync("entwicklung", "In Arbeit");
        await mi.LiveKarte.BeobachteBahnersetzungenAsync();
        var lesungen = mi.LiveKarte.ZaehleLesungen();
        var gehalten = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        var antwort = await mi.LiveKarte.HalteDieAntwortDerNaechstenAenderungAnAsync();
        try
        {
            await mi.Felder.WaehleAsync("klasse", "Funktion");
            if (stromVorAntwort)
            {
                await antwort.Angefragt.WaitAsync(TimeSpan.FromSeconds(10));
                await mi.LiveKarte.WarteAufWeckrufeAsync(1);
                await gehalten.WarteAufAsync(1);
                antwort.Freigeben();
                await mi.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
            }
            else
            {
                antwort.Freigeben();
                await mi.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
                await gehalten.WarteAufAsync(1);
                await mi.LiveKarte.MeldeAufgabeAsync(0, fall.Login);
            }

            await gehalten.GibFreiAsync(0);
            await mi.LiveKarte.ZeigtKartenklasseAsync(fall.Login, "Funktion");
            await gehalten.WarteAufAsync(2);
            await gehalten.GibFreiAsync(1);
            await mi.WarteEinenZeichenschrittAsync();

            Assert.That(lesungen(), Has.Length.LessThanOrEqualTo(2));
            Assert.That(await mi.LiveKarte.BahnersetzungenAsync(spalte), Is.EqualTo(1), "derselbe Stand ersetzt die Bahn nur einmal");
            await mi.LiveKarte.ZeigtKartenklasseAsync(fall.Login, "Funktion");
        }
        finally
        {
            antwort.Freigeben();
            gehalten.GibAllesFrei();
        }
    }

    // „Board offen halten, dann `fragen` als „Ich habe Fragen“ in Violett einrichten und per API setzen. Name und Farbe müssen ohne
    // Neuladen dem Stand nach F5 entsprechen.“
    [Test]
    [CancelAfter(120_000)]
    public async Task B2_Wenn_ein_Signal_nach_dem_Laden_eingerichtet_wird_dann_zeigt_die_Karte_Name_und_Farbe_wie_nach_F5()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();

        await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
        var gesetzt = await fall.WennSignalGesetztWirdAsync(fall.Superadmin, fall.Login, "fragen");
        Assert.That(gesetzt.Status, Is.EqualTo(200));

        await jb.LiveKarte.WarteAufSignalnamenAsync(fall.Login, "Ich habe Fragen");
        var live = await jb.LiveKarte.SignalzeichenAsync(fall.Login);
        await jb.LiveKarte.LadeNeuAsync();
        var nachF5 = await jb.LiveKarte.SignalzeichenAsync(fall.Login);

        Assert.That(nachF5.Farbig, Is.True);
        Assert.That(live, Is.EqualTo(nachF5));
    }

    // „Fremden Titel ändern; Spaltenlesung mit Timeout oder 503 beantworten. Keine Anlagebehauptung, Karte und Fokus bleiben erhalten.“
    [TestCase(Ladeausfall.KeineAntwort)]
    [TestCase(Ladeausfall.Serverfehler)]
    [CancelAfter(120_000)]
    public async Task B3_Wenn_das_Live_Nachlesen_scheitert_dann_behauptet_die_Sicht_keine_Anlage_und_Karte_und_Fokus_bleiben(Ladeausfall ausfall)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        await jb.LiveKarte.FokussiereAsync(fall.Login);
        await jb.Boardsicht.LasseSpaltenlesenScheiternAsync("entwicklung", ausfall);

        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = "Login absichern" });

        await jb.LiveKarte.ZeigtSpaltenfehlerOhneAnlagebehauptungAsync("In Arbeit");
        await jb.LiveKarte.KartenlinkHeisstAsync(fall.Login, "#1 Login reparieren");
        await jb.LiveKarte.IstFokussiertAsync(fall.Login);

        await jb.Boardsicht.HebeAbfangenAufAsync();
        await jb.LiveKarte.LadeDieSpalteNeuAsync();
        await jb.LiveKarte.KartenlinkHeisstAsync(fall.Login, "#1 Login absichern");
        await jb.LiveKarte.ZeigtKeinenSpaltenfehlerAsync();
    }

    // „Live-GET für Spalte A zurückhalten, dann einen eigenen Zug aus oder nach A bestätigen. Erwartet: höchstens ein laufender GET je
    // Spalte“ — und die Antwort, die vor dem Zug gelesen wurde, zeichnet den alten Stand nicht wieder.
    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(120_000)]
    public async Task B4_Wenn_ein_Live_Nachlesen_haengt_und_ein_eigener_Zug_bestaetigt_wird_dann_liest_hoechstens_eine_Lesung_je_Spalte(bool liveAufQuellspalte)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var quelle = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var ziel = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var live = liveAufQuellspalte ? quelle : ziel;
        var lesungen = mi.LiveKarte.ZaehleLesungen();
        var gehalten = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            await fall.WennDerSuperadminDieFelderSetztAsync(liveAufQuellspalte ? fall.Rechnung : fall.Login,
                new { titel = liveAufQuellspalte ? "Rechnung freigeben" : "Login absichern" });
            await gehalten.WarteAufAsync(1);

            await mi.LiveKarte.ZieheInSpalteAsync(fall.Rechnung, ziel);
            await mi.LiveKarte.WarteAufBestaetigtenZugAsync();
            await gehalten.WarteAufAsync(2);
            await mi.WarteEinenZeichenschrittAsync();
            Assert.That(lesungen().Count(pfad => pfad.EndsWith($"/spalten/{live}/karten", StringComparison.Ordinal)), Is.EqualTo(1),
                "je Spalte höchstens ein laufender GET");

            await gehalten.GibFreiAsync(0);
            await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "2"), ("Erledigt", "0"));
            await gehalten.WarteAufAsync(3);
            await gehalten.GibFreiAsync(1);
            // Der eigene Zug meldet sich selbst über den Strom (R00086 F0023): weitere Lesungen dieser Meldung kommen frei.
            gehalten.GibAllesFrei();
            if (liveAufQuellspalte)
            {
                await mi.Boardsicht.ZeigtKartenAsync(1, "Rechnung freigeben", "Login reparieren");
            }
            else
            {
                await mi.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen", "Login absichern");
            }

            await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "2"), ("Erledigt", "0"));
        }
        finally
        {
            gehalten.GibAllesFrei();
        }
    }

    // „Live-Neuzeichnen ändert `scrollTop` der Spalte nicht (Fokus mit `preventScroll`).“ Eine obere Karte hat den Fokus, die Spalte
    // ist weggescrollt, die zweite Sitzung ändert den Titel der fokussierten oder einer Nachbarkarte ohne Höhenänderung.
    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(120_000)]
    public async Task S1_Wenn_ein_Live_Neuzeichnen_die_gescrollte_Spalte_trifft_dann_bleibt_scrollTop_und_Fokus(bool fokussierteKarteAendertSich)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenFuenfzigNeuereAufgabenAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.LiveKarte.SetzeFenstergroesseAsync(1280, 500);
        var spalte = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var karten = await mi.LiveKarte.KartenDerSpalteAsync(spalte);
        await mi.LiveKarte.FokussiereAsync(karten[0]);
        await mi.LiveKarte.ScrolleDieSpalteAsync(spalte, 440);
        var vorher = await mi.LiveKarte.ScrollTopAsync(spalte);
        Assert.That(vorher, Is.GreaterThan(300));

        var geaenderte = karten[fokussierteKarteAendertSich ? 0 : 1];
        await fall.WennDerSuperadminDieFelderSetztAsync(geaenderte, new { titel = "Zuerst geändert" });
        await mi.LiveKarte.WarteAufKartentitelAsync(geaenderte, "Zuerst geändert");
        await mi.WarteEinenZeichenschrittAsync();

        Assert.That(await mi.LiveKarte.ScrollTopAsync(spalte), Is.EqualTo(vorher).Within(0.5));
        await mi.LiveKarte.IstFokussiertAsync(karten[0]);
    }

    // „Bei Höhenänderung bleibt der sichtbare Anker am Platz“: wächst eine obere Karte, rutscht die sichtbare Karte (mit Fokus oder,
    // ohne Fokus, die erste sichtbare) nicht nach unten.
    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(120_000)]
    public async Task S2_Wenn_eine_obere_Karte_waechst_dann_bleibt_die_sichtbare_Karte_am_Platz(bool mitFokus)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenFuenfzigNeuereAufgabenAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.LiveKarte.SetzeFenstergroesseAsync(1280, 500);
        var spalte = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var karten = await mi.LiveKarte.KartenDerSpalteAsync(spalte);
        await mi.LiveKarte.ScrolleDieSpalteAsync(spalte, 440);
        var anker = await mi.LiveKarte.ErsteSichtbareKarteAsync(spalte);
        if (mitFokus)
        {
            anker = karten[Array.IndexOf(karten, anker) + 1];
            await mi.LiveKarte.FokussiereAsync(anker);
            await mi.LiveKarte.ScrolleDieSpalteAsync(spalte, 440);
        }

        var abstandVorher = await mi.LiveKarte.AbstandZurListeAsync(spalte, anker);
        var hoeheVorher = await mi.LiveKarte.ScrollhoeheAsync(spalte);

        await fall.WennDerSuperadminDieFelderSetztAsync(karten[0],
            new { titel = "Ein so langer Titel, dass die Karte in mehrere Zeilen umbricht und die Spalte darunter nach unten rutschen würde" });
        await mi.LiveKarte.WarteAufKartentitelAsync(karten[0], "Ein so langer Titel, dass die Karte in mehrere Zeilen umbricht und die Spalte darunter nach unten rutschen würde");
        await mi.WarteEinenZeichenschrittAsync();

        Assert.That(await mi.LiveKarte.ScrollhoeheAsync(spalte), Is.GreaterThan(hoeheVorher), "die obere Karte ist gewachsen");
        Assert.That(await mi.LiveKarte.AbstandZurListeAsync(spalte, anker), Is.EqualTo(abstandVorher).Within(1));
        if (mitFokus)
        {
            await mi.LiveKarte.IstFokussiertAsync(anker);
        }
    }

    // Dasselbe waagerecht: liegt die Spalte mit dem Fokus nicht im Bild, holt das Neuzeichnen sie nicht zurück.
    [Test]
    [CancelAfter(120_000)]
    public async Task S3_Wenn_ein_Live_Neuzeichnen_eine_ausserhalb_liegende_Spalte_trifft_dann_scrollen_die_Bahnen_nicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.LiveKarte.SetzeFenstergroesseAsync(360, 700);
        await mi.LiveKarte.FokussiereAsync(fall.Rechnung);
        var vorher = await mi.LiveKarte.ScrolleDieBahnenNachRechtsAsync(fall.Rechnung);
        Assert.That(vorher, Is.GreaterThan(0));

        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Rechnung, new { titel = "Rechnung freigeben" });
        await mi.LiveKarte.WarteAufKartentitelAsync(fall.Rechnung, "Rechnung freigeben");
        await mi.WarteEinenZeichenschrittAsync();

        Assert.That(await mi.LiveKarte.ScrollLinksAsync(), Is.EqualTo(vorher).Within(0.5));
        await mi.LiveKarte.IstFokussiertAsync(fall.Rechnung);
    }

    private static async Task SpeichereUndPruefeEigenesFeldAsync(Treiber.Anmeldeseite mi, Guid karte, string feld)
    {
        switch (feld)
        {
            case "klasse":
                await mi.Felder.WaehleAsync("klasse", "Funktion");
                await mi.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
                await mi.LiveKarte.ZeigtKlasseWieImFensterAsync(karte, "Funktion");
                break;
            case "labels":
                await mi.Felder.SchreibeLabelsAsync("ui");
                await mi.Felder.DrueckeAsync("Enter");
                await mi.Felder.ZeigtStatusAsync("labels", "Labels gespeichert.");
                await mi.LiveKarte.ZeigtMetadatumAsync(karte, "ui");
                break;
            case "faellig":
                await mi.Felder.SchreibeDatumAsync("24.12.2026");
                await mi.Felder.DrueckeAsync("Enter");
                await mi.LiveKarte.ZeigtMetadatumAsync(karte, "24.12.2026");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(feld));
        }
    }
}
