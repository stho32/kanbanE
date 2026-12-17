using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class FortschrittImBrowserTests
{
    [Test]
    public async Task Wenn_der_Agent_meldet_und_entfernt_dann_folgt_die_Karte_ohne_Neuladen()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.GegebenMiImBrowserAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Fortschritt.KarteTraegtKeinenFortschrittAsync(welt.Login);
        var lesungen = mi.LiveKarte.ZaehleAufgabenlesungen(welt.Login);
        await mi.Fortschritt.StelleDieUhrVorAsync(TimeSpan.FromHours(3.1));

        var gesetzt = await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":75,"kurzstatus":"Teste Abschnitt 3"}""", key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(gesetzt);
        await mi.Fortschritt.KarteZeigtFortschrittAsync(welt.Login, 75, "Teste Abschnitt 3");
        await mi.Fortschritt.KarteZeigtAlterAsync(welt.Login, "vor 3 Std.");
        foreach (var thema in new[] { ColorScheme.Light, ColorScheme.Dark })
        {
            await mi.EmuliereFarbschemaAsync(thema);
            var kontraste = await mi.Feldkontrast.MesseDenKartenfortschrittAsync(welt.Login);
            Assert.That(kontraste[0], Is.GreaterThanOrEqualTo(3), $"Balken: {thema}");
            Assert.That(kontraste[1], Is.GreaterThanOrEqualTo(4.5), $"Kurzstatus: {thema}");
        }

        var nurText = await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"kurzstatus":"Warte auf Review"}""", key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(nurText);
        await mi.Fortschritt.KarteZeigtFortschrittAsync(welt.Login, null, "Warte auf Review");
        const string alsText = """<img src=x alt="Probe">""";
        var fremdtext = await welt.WennFortschrittGesetztWirdAsync(welt.Login,
            JsonSerializer.Serialize(new { prozent = 0, kurzstatus = alsText }), key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(fremdtext);
        await mi.Fortschritt.KarteZeigtFortschrittAsync(welt.Login, 0, alsText);
        await mi.Fortschritt.KarteHaeltZweiZeilenEinAsync(welt.Login);
        var langerText = new string('W', 120);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(await welt.WennFortschrittGesetztWirdAsync(welt.Login,
            JsonSerializer.Serialize(new { kurzstatus = langerText }), key: agent));
        foreach (var breite in new[] { 360, 320 })
        {
            await mi.LiveKarte.SetzeFenstergroesseAsync(breite, 700);
            await mi.Fortschritt.KarteRendertKurzstatusNurAlsTextAsync(welt.Login, langerText);
            await mi.Fortschritt.KarteHaeltZweiZeilenEinAsync(welt.Login);
        }

        var entfernt = await welt.WennFortschrittEntferntWirdAsync(welt.Login, key: agent);
        Assert.That(entfernt.Status, Is.EqualTo(204));
        await mi.Fortschritt.KarteTraegtKeinenFortschrittAsync(welt.Login);
        Assert.That(lesungen(), Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Agent_bei_offenem_Beschreibungsentwurf_meldet_dann_bleibt_der_Entwurf_speicherbar()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var browserdialoge = mi.Fortschritt.BeobachteBrowserdialoge();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        await mi.Beschreibung.WaehleDenStiftAsync();
        await mi.Beschreibung.FuegeEinAsync("Neuer Ansatz");

        var gesetzt = await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":75}""", key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(gesetzt);
        await mi.Fortschritt.FensterZeigtProzentAsync(75);
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo("Neuer Ansatz"));
        await mi.Beschreibung.ZeigtStandAsync(1);
        await mi.Fortschritt.KeinHinweisAufFremdeAenderungAsync();
        await mi.Beschreibung.KlickeAsync("Speichern");
        await mi.Beschreibung.ZeigtStandAsync(2);
        Assert.That(await mi.Beschreibung.LesetextAsync(), Does.Contain("Neuer Ansatz"));
        await mi.Beschreibung.WaehleDenStiftAsync();
        await mi.Beschreibung.HaengeAnAsync(" bleibt");
        await welt.WennDerSuperadminDieFelderSetztAsync(welt.Login, new { titel = "Anderer Titel" });
        await mi.Beschreibung.ZeigtStatusAsync("Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.");
        Assert.That(browserdialoge(), Is.Zero);
    }

    [Test]
    public async Task Wenn_auf_der_ersten_Seite_50_Karten_stehen_dann_haben_genau_die_mit_Prozent_einen_Balken()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var karten = await welt.GegebenFuenfzigKartenMitGemischtemFortschrittAsync();
        await using var mi = await welt.GegebenMiImBrowserAsync();
        var spalte = await welt.SpalteAsync("entwicklung", "In Arbeit");

        Assert.That(await mi.LiveKarte.KartenDerSpalteAsync(spalte), Is.EquivalentTo(karten.Keys));
        foreach (var (aufgabe, prozent) in karten)
        {
            if (prozent is int wert)
            {
                await mi.Fortschritt.KarteZeigtProzentAsync(aufgabe, wert);
            }
            else
            {
                await mi.Fortschritt.KarteTraegtKeinenFortschrittAsync(aufgabe);
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_im_Fenster_meldet_dann_gelten_die_Grenzen_des_Servers_und_sie_kann_entfernen(bool mitEnter)
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var browserdialoge = mi.Fortschritt.BeobachteBrowserdialoge();
        var sendungen = mi.Fortschritt.ZaehleSchreibanfragen();
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("101", "");
        await mi.Fortschritt.SpeichereAsync();
        await mi.Fortschritt.ZeigtEingabefehlerAsync("Gib eine ganze Zahl von 0 bis 100 ein.");
        await mi.Fortschritt.GibEinAsync("-1", "");
        await mi.Fortschritt.SpeichereAsync();
        await mi.Fortschritt.ZeigtEingabefehlerAsync("Gib eine ganze Zahl von 0 bis 100 ein.");
        await mi.Fortschritt.GibEinAsync("75.5", "");
        await mi.Fortschritt.SpeichereAsync();
        await mi.Fortschritt.ZeigtEingabefehlerAsync("Gib eine ganze Zahl von 0 bis 100 ein.");
        await mi.Fortschritt.GibEinAsync("", "");
        await mi.Fortschritt.SpeichereAsync();
        await mi.Fortschritt.ZeigtEingabefehlerAsync("Gib einen Prozentwert oder einen Kurzstatus ein.");
        await mi.Fortschritt.GibEinAsync("40", string.Concat(Enumerable.Repeat("\U0001D11E", 121)));
        await mi.Fortschritt.SpeichereAsync();
        await mi.Fortschritt.ZeigtEingabefehlerAsync("Der Kurzstatus darf höchstens 120 Zeichen haben.");
        Assert.That(sendungen(), Is.Empty);

        const string kurzstatus = "Warte auf Review";
        await mi.Fortschritt.GibEinAsync("40", kurzstatus);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await mi.Fortschritt.HalteSchreibantwortAsync(welt.Login, weiter.Task);
        try
        {
            if (mitEnter)
            {
                await mi.Fortschritt.DrueckeZweimalEnterAsync();
            }
            else
            {
                await mi.Fortschritt.DoppelklickeSpeichernAsync();
            }

            await mi.Fortschritt.SpeichernIstGesperrtAsync();
            TestContext.Out.WriteLine($"Fokus beim Senden: {await mi.Fortschritt.AktiverFokusAsync()}");
            Assert.That(sendungen(), Is.EqualTo(new[] { "PUT" }));
        }
        finally
        {
            weiter.TrySetResult();
        }

        await mi.Fortschritt.FensterZeigtProzentAsync(40);
        await mi.Fortschritt.FensterNenntSetzendeAsync("Mira Imhof (mi)");
        await mi.Fortschritt.FensterZeigtKurzstatusAsync(kurzstatus);
        TestContext.Out.WriteLine($"Fokus nach Antwort: {await mi.Fortschritt.AktiverFokusAsync()}");
        await mi.Fortschritt.BearbeitenHatFokusAsync();
        await mi.Fortschritt.BearbeiteAsync();
        var genauHundertzwanzig = string.Concat(Enumerable.Repeat("\U0001D11E", 120));
        await mi.Fortschritt.GibEinAsync("40", genauHundertzwanzig);
        await mi.Fortschritt.SpeichereAsync();
        await mi.Fortschritt.FensterZeigtKurzstatusAsync(genauHundertzwanzig);
        await using var jb = await welt.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(welt.Login), "board");
        await jb.Fortschritt.FensterZeigtProzentAsync(40);
        await jb.Fortschritt.FensterIstNurLesbarAsync();
        await mi.Fortschritt.BearbeiteAsync();
        await mi.Fortschritt.EntferneAsync();
        await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        await mi.Fortschritt.SetzenHatFokusAsync();
        Assert.That(sendungen(), Is.EqualTo(new[] { "PUT", "PUT", "DELETE" }));
        Assert.That(browserdialoge(), Is.Zero);
    }

    [Test]
    public async Task Wenn_mehrzeiliger_Text_eingefuegt_wird_dann_bleibt_er_ein_sichtbarer_Feldfehler()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var sendungen = mi.Fortschritt.ZaehleSchreibanfragen();
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("40", "");

        Assert.That(await mi.Fortschritt.FuegeKurzstatusEinAsync("Erste Zeile\nZweite Zeile"), Is.False);
        await mi.Fortschritt.ZeigtEingabefehlerAsync("Gib eine einzelne Zeile ohne Steuerzeichen ein.");
        await mi.Fortschritt.SpeichereAsync();
        Assert.That(sendungen(), Is.Empty);

        await mi.Fortschritt.GibEinAsync("40", "Warte auf Review");
        await mi.Fortschritt.SpeichereAsync();
        await mi.Fortschritt.FensterZeigtKurzstatusAsync("Warte auf Review");
        Assert.That(sendungen(), Is.EqualTo(new[] { "PUT" }));
    }

    [Test]
    public async Task Wenn_fuenfzig_Weckrufe_waehrend_einer_Lesung_eintreffen_dann_haben_Karte_und_Fenster_nur_eine_Folgelesung()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("60", "Entwurf");
        var fensterlesung = await mi.Fortschritt.HalteFensterlesungenAnAsync(welt.Login);
        var spaltenlesung = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        var leseSpalte = mi.LiveKarte.ZaehleLesungen();
        try
        {
            AufgabeLesen.DannLiefertDieAntwortFortschritt(
                await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":41}""", key: agent));
            await fensterlesung.WarteAufAsync(1);
            await spaltenlesung.WarteAufAsync(1);
            AufgabeLesen.DannLiefertDieAntwortFortschritt(
                await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":91}""", key: agent));
            await mi.Fortschritt.SendeFortschrittswelleAsync(welt.Login, 50);
            Assert.That(fensterlesung.Lesungen, Is.EqualTo(1));
            Assert.That(leseSpalte(), Has.Length.EqualTo(1));

            fensterlesung.Gib();
            await spaltenlesung.GibFreiAsync(0);
            await fensterlesung.WarteAufAsync(1);
            await spaltenlesung.WarteAufAsync(2);
            fensterlesung.Gib();
            await spaltenlesung.GibFreiAsync(1);
            await mi.Fortschritt.FensterZeigtProzentAsync(91);
            Assert.That(fensterlesung.Lesungen, Is.EqualTo(2));
            Assert.That(leseSpalte(), Has.Length.EqualTo(2));
            await mi.Fortschritt.FensterZeigtEntwurfAsync("60", "Entwurf");
            await mi.Fortschritt.SendeFortschrittswelleAsync(welt.Gehalt, 1);
            await mi.WarteEinenZeichenschrittAsync();
            Assert.That(fensterlesung.Lesungen, Is.EqualTo(2));
            Assert.That(leseSpalte(), Has.Length.EqualTo(2), "keine Lesung für eine nicht gezeigte Aufgabe");
            await mi.Aufgabenfenster.KlickeSchliessenAsync();
            await mi.Fortschritt.KarteZeigtProzentAsync(welt.Login, 91);
        }
        finally
        {
            spaltenlesung.GibAllesFrei();
            fensterlesung.LasseAbJetztDurch();
        }
    }

    [TestCase(500, 200)]
    [TestCase(500, 503)]
    [TestCase(408, 200)]
    [TestCase(0, 200)]
    public async Task Wenn_das_Speichern_unbestaetigt_bleibt_dann_liest_das_Fenster_ohne_erneut_zu_schreiben(int schreibstatus, int lesestatus)
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var schreiben = mi.Fortschritt.ZaehleSchreibanfragen();
        await mi.Fortschritt.LasseSchreibenFehlschlagenAsync(welt.Login, schreibstatus);
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("40", "Warte auf Review");
        var lesung = await mi.Fortschritt.HalteFensterlesungenAnAsync(welt.Login);

        try
        {
            await mi.Fortschritt.SpeichereAsync();
            await mi.Fortschritt.FensterZeigtUnbestaetigtenStandAsync();
            await lesung.WarteAufAsync(1);
            lesung.Gib(lesestatus);
            var erwarteteLesungen = 1;
            if (lesestatus == 503)
            {
                await mi.Fortschritt.NachlesenKannWiederholtWerdenAsync();
                await mi.Fortschritt.StandErneutLadenAsync();
                await lesung.WarteAufAsync(1);
                lesung.Gib();
                erwarteteLesungen = 2;
            }

            await mi.Fortschritt.NachlesenWarErfolgreichAsync();
            await mi.Fortschritt.FensterZeigtEntwurfAsync("40", "Warte auf Review");
            Assert.That(lesung.Lesungen, Is.EqualTo(erwarteteLesungen));
            Assert.That(schreiben(), Is.EqualTo(new[] { "PUT" }));
        }
        finally
        {
            lesung.LasseAbJetztDurch();
        }
    }

    [Test]
    public async Task Wenn_nur_Kurzstatus_gesetzt_ist_dann_zeigt_das_schmale_Fenster_den_vollen_Text_ohne_Balken()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        const string anfang = """<img src=x alt="Probe">""";
        var kurzstatus = anfang + new string('W', 120 - anfang.Length);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(await welt.WennFortschrittGesetztWirdAsync(welt.Login,
            JsonSerializer.Serialize(new { kurzstatus }), cookie: await welt.MiAsync()));
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);

        foreach (var thema in new[] { ColorScheme.Light, ColorScheme.Dark })
        {
            await mi.EmuliereFarbschemaAsync(thema);
            foreach (var breite in new[] { 360, 320 })
            {
                await mi.LiveKarte.SetzeFenstergroesseAsync(breite, 700);
                await mi.Fortschritt.FensterZeigtNurDenKurzstatusOhneUeberlaufAsync(kurzstatus);
                var kontrast = await mi.Feldkontrast.MissTextkontrastAsync("[data-abschnitt='fortschritt'] .fortschritt-kurz");
                Assert.That(kontrast.Single().Kontrast, Is.GreaterThanOrEqualTo(4.5), $"{thema}, {breite}px");
            }
        }
    }

    [Test]
    public async Task Wenn_Fortschritt_waehrend_der_Erstlesung_eintrifft_dann_gewinnt_der_nachgelesene_Stand()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.GegebenMiImBrowserAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var lesung = await mi.Fortschritt.HalteFensterlesungenAnAsync(welt.Login);
        try
        {
            await mi.Boardsicht.OeffneKarteAsync(welt.Login);
            await lesung.WarteAufAsync(1);
            AufgabeLesen.DannLiefertDieAntwortFortschritt(
                await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":75}""", key: agent));
            await mi.Fortschritt.KarteUnterDemFensterZeigtProzentAsync(welt.Login, 75);
            Assert.That(lesung.Lesungen, Is.EqualTo(1), "keine konkurrierende Lesung vor der Erstzeichnung");
            lesung.Gib();
            await lesung.WarteAufAsync(1);
            lesung.Gib();
            await mi.Fortschritt.FensterZeigtProzentAsync(75);
            Assert.That(lesung.Lesungen, Is.EqualTo(2));
        }
        finally
        {
            lesung.LasseAbJetztDurch();
        }
    }

    [Test]
    public async Task Wenn_das_Bearbeiten_nicht_mehr_erlaubt_ist_dann_wird_nachgelesen_und_der_Hinweis_hat_Fokus()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("40", "Warte auf Review");
        var lesen = mi.LiveKarte.ZaehleAufgabenlesungen(welt.Login);
        await welt.GegebenMiIstAufEntwicklungNurEingeladenAsync();
        var antwort = mi.Fortschritt.WarteAufSchreibantwortAsync(welt.Login);
        var nachlesen = mi.Boardsicht.BeobachteDasNachlesenDerAufgabeAsync(welt.Login);

        await mi.Fortschritt.SpeichereAsync();

        Assert.That((await antwort).Status, Is.EqualTo(403));
        await nachlesen;
        await mi.Fortschritt.FehlendesRechtIstFokussiertAsync();
        await mi.Fortschritt.FensterIstNurLesbarAsync();
        Assert.That(lesen(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Aufgabe_nicht_mehr_sichtbar_ist_dann_zeigt_das_Fenster_den_Nichtgefundenstand_mit_Fokus()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        // Anders als die Anlegerin mi verliert jb mit dem letzten Board die Sicht (ADR-0123).
        await welt.GegebenJbBearbeitetEntwicklungAsync();
        await using var jb = await welt.WennJbDasFensterOeffnetAsync(welt.Login);
        await jb.Fortschritt.BeginneZuSetzenAsync();
        await jb.Fortschritt.GibEinAsync("40", "Warte auf Review");
        await welt.GegebenDieAufgabeIstVomBoardGenommenAsync(welt.Login, "entwicklung");
        var lesen = jb.LiveKarte.ZaehleAufgabenlesungen(welt.Login);
        var antwort = jb.Fortschritt.WarteAufSchreibantwortAsync(welt.Login);

        await jb.Fortschritt.SpeichereAsync();

        Assert.That((await antwort).Status, Is.EqualTo(404));
        await jb.Aufgabenfenster.ZeigtZustandAsync("Aufgabe nicht gefunden");
        await jb.Aufgabenfenster.FokusLiegtImFensterAsync();
        Assert.That(lesen(), Is.EqualTo(1));
    }

    [TestCase(400, "fortschritt.kurzstatus-ungueltig", "Gib eine einzelne Zeile ohne Steuerzeichen ein.")]
    [TestCase(413, "anfrage.zu-gross", "Der Kurzstatus darf höchstens 120 Zeichen haben.")]
    public async Task Wenn_der_Server_die_Eingabe_abweist_dann_bleibt_der_Entwurf_mit_Feldfehler_und_einer_Lesung(
        int status, string fehler, string meldung)
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("40", "Warte auf Review");
        var schreiben = mi.Fortschritt.ZaehleSchreibanfragen();
        var lesen = mi.LiveKarte.ZaehleAufgabenlesungen(welt.Login);
        await mi.Fortschritt.LasseSchreibenFehlschlagenAsync(welt.Login, status, JsonSerializer.Serialize(new { fehler }));
        var nachlesen = mi.Boardsicht.BeobachteDasNachlesenDerAufgabeAsync(welt.Login);

        await mi.Fortschritt.SpeichereAsync();

        await nachlesen;
        await mi.Fortschritt.ZeigtEingabefehlerAsync(meldung);
        await mi.Fortschritt.FensterZeigtEntwurfAsync("40", "Warte auf Review");
        Assert.That(schreiben(), Is.EqualTo(new[] { "PUT" }));
        Assert.That(lesen(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Escape_im_Fortschrittseditor_gedrueckt_wird_dann_schliesst_nur_der_Editor_ohne_Request()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var sendungen = mi.Fortschritt.ZaehleSchreibanfragen();
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("40", "Warte auf Review");

        await mi.Aufgabenfenster.DrueckeEscapeAsync();

        await mi.Aufgabenfenster.IstOffenAsync();
        await mi.Fortschritt.SetzenHatFokusAsync();
        await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        Assert.That(sendungen(), Is.Empty);
    }

    public enum Schliessweg
    {
        Kreuz,
        Zurueck,
        Aufgabenwechsel
    }

    public enum Schreibausgang
    {
        Gesetzt = 200,
        Formfehler = 400,
        OhneRecht = 403,
        NichtGefunden = 404,
        Frist = 408,
        ZuGross = 413,
        Serverfehler = 503
    }

    public static IEnumerable<TestCaseData> Schliessmatrix() =>
        from weg in Enum.GetValues<Schliessweg>()
        from ausgang in Enum.GetValues<Schreibausgang>()
        select new TestCaseData(weg, ausgang).SetName($"B1054_{weg}_{ausgang}_spaete_Antwort");

    [TestCaseSource(nameof(Schliessmatrix))]
    public async Task Wenn_das_Fenster_beim_Senden_schliesst_dann_zeichnet_die_verspaetete_Antwort_nicht_ins_naechste_Fenster(
        Schliessweg weg, Schreibausgang ausgang)
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Boardsicht.OeffneKarteAsync(welt.Login);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await mi.Fortschritt.HalteSchreibantwortAsync(welt.Login, weiter.Task, (int)ausgang);
        var antwort = mi.Fortschritt.WarteAufSchreibantwortAsync(welt.Login);
        var sendungen = mi.Fortschritt.ZaehleSchreibanfragen();
        try
        {
            await mi.Fortschritt.BeginneZuSetzenAsync();
            await mi.Fortschritt.GibEinAsync("40", "Warte auf Review");
            await mi.Fortschritt.SpeichereAsync();
            await mi.Fortschritt.SpeichernIstGesperrtAsync();
            await WechsleDieAufgabeAsync(mi, welt, weg);
            await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        }
        finally
        {
            weiter.TrySetResult();
        }

        Assert.That((await antwort).Status, Is.EqualTo((int)ausgang));
        await mi.WarteEinenZeichenschrittAsync();
        await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        Assert.That(sendungen(), Is.EqualTo(new[] { "PUT" }));
        if (ausgang == Schreibausgang.Gesetzt)
        {
            await mi.Aufgabenfenster.KlickeSchliessenAsync();
            await mi.Fortschritt.KarteZeigtProzentAsync(welt.Login, 40);
        }
    }

    private static async Task WechsleDieAufgabeAsync(Anmeldeseite mi, AufgabeLesen welt, Schliessweg weg)
    {
        switch (weg)
        {
            case Schliessweg.Kreuz:
                await mi.Aufgabenfenster.KlickeSchliessenAsync();
                break;
            case Schliessweg.Zurueck:
                await mi.Aufgabenfenster.ZurueckAsync();
                break;
            case Schliessweg.Aufgabenwechsel:
                await mi.OeffneHashAsync(AufgabeLesen.Fensteradresse(welt.Rechnung)[1..]);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(weg));
        }

        await mi.Boardsicht.OeffneKarteAsync(welt.Rechnung);
    }
}
