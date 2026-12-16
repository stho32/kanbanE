using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00048 K1–K6 und die Bubbles B0547–B0552 im Browser: jedes Kriterium prüft Browser-Eigenes (Rollen und Zustände des Menüs, Tastatur,
// Fokus, Darstellung); kein Interactor, die Regel `ansichten` des Servers ist mit R00042 belegt.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AnsichtenImBrowserTests
{
    private static IReadOnlyList<string> VierAnsichten => ["Inhalt", "Zeiten", "Details", "Verlauf"];

    public enum Nutzer
    {
        Mi,
        Jb
    }

    [TestCase(Nutzer.Mi)]
    [TestCase(Nutzer.Jb)]
    public async Task K1_Wenn_das_Fenster_oeffnet_dann_bietet_das_Menue_Inhalt_Zeiten_Details_Verlauf_an_und_Inhalt_ist_gewaehlt(Nutzer nutzer)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = nutzer == Nutzer.Mi ? await fall.GegebenMiImBrowserAsync() : await fall.GegebenJbImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;

        await fenster.KlickeKarteAsync("Login reparieren");

        Assert.That(await ansichten.ReiterAsync(), Is.EqualTo(VierAnsichten));
        await ansichten.IstGewaehltAsync("Inhalt");
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        await fenster.ZeigtPlatzierungenAsync("EntwicklungIn Arbeit");
        await fenster.ZeigtZustaendigeAsync("mi Mira Imhof");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K2_B0551_Wenn_mi_per_Klick_wechselt_dann_ist_je_genau_diese_Ansicht_gewaehlt_mit_Leerzustand_und_ohne_weiteren_Aufruf()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        seite.VergissApiAnfragen();
        await fenster.KlickeKarteAsync("Login reparieren");
        await ansichten.IstGewaehltAsync("Inhalt");
        await ansichten.MarkiereDenBereichAsync("Inhalt");

        await ansichten.WaehleAsync("Zeiten");
        await ansichten.IstGewaehltAsync("Zeiten");
        await ansichten.BereichZeigtAsync("Zeiten", "Noch keine Zeiten erfasst.");
        await ansichten.WaehleAsync("Details");
        await ansichten.IstGewaehltAsync("Details");
        await ansichten.BereichZeigtAsync("Details", "Noch keine Durchläufe erfasst.");
        await ansichten.WaehleAsync("Verlauf");
        await ansichten.IstGewaehltAsync("Verlauf");
        await ansichten.BereichEnthaeltAsync("Verlauf", "Aufgabe angelegt.");
        await ansichten.WaehleAsync("Inhalt");
        await ansichten.IstGewaehltAsync("Inhalt");
        Assert.That(await ansichten.BereichIstMarkiertAsync("Inhalt"), Is.True, "Inhalt wurde nur gezeigt, nicht neu gebaut");
        await ansichten.WaehleAsync("Zeiten");
        await ansichten.BereichZeigtAsync("Zeiten", "Noch keine Zeiten erfasst.");

        Assert.That(seite.ApiAnfragen.Where(anfrage => anfrage.Contains("/api/aufgaben", StringComparison.Ordinal)),
            Is.EquivalentTo(new[] { $"GET /api/aufgaben/{fall.Login}", $"GET /api/aufgaben/{fall.Login}/kommentare", $"GET /api/aufgaben/{fall.Login}/verlauf" }),
            "beim Öffnen je ein Aufruf für Aufgabe und Kommentare (I0105), die Ansicht „Verlauf“ liest einmal beim ersten Wählen (I0113), sonst löst der Ansichtswechsel keinen weiteren aus");

        await fenster.KlickeSchliessenAsync();
        await fenster.IstZuAsync();
        await fenster.KlickeKarteAsync("Login reparieren");
        await ansichten.IstGewaehltAsync("Inhalt");
        Assert.That(await ansichten.MarkierungIstImFensterAsync(), Is.False, "Positivkontrolle: nach Schließen und Öffnen neu gebaut");
    }

    [Test]
    public async Task B0548_Wenn_das_Zeichnen_einer_Ansicht_scheitert_dann_Meldung_nur_in_ihrem_Bereich_und_erneutes_Waehlen_zeichnet_einmal_neu()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        await ansichten.MeldeZaehlendeAnsichtAnAsync("details", "Details", wirftZuerst: true);
        await fenster.KlickeKarteAsync("Login reparieren");

        await ansichten.WaehleAsync("Details");
        await ansichten.IstGewaehltAsync("Details");
        await ansichten.BereichZeigtFehlerAsync("Details");
        await ansichten.WaehleAsync("Zeiten");
        await ansichten.BereichZeigtAsync("Zeiten", "Noch keine Zeiten erfasst.");
        await ansichten.WaehleAsync("Inhalt");
        await ansichten.IstGewaehltAsync("Inhalt");
        Assert.That(await ansichten.ZeichnungenAsync(), Is.EqualTo(1));

        await ansichten.LasseDieAnsichtGelingenAsync();
        await ansichten.WaehleAsync("Details");
        await ansichten.BereichZeigtAsync("Details", "Probe gezeichnet");
        await ansichten.WaehleAsync("Verlauf");
        await ansichten.WaehleAsync("Details");
        await ansichten.BereichZeigtAsync("Details", "Probe gezeichnet");
        Assert.That(await ansichten.ZeichnungenAsync(), Is.EqualTo(2), "einmal gescheitert, einmal gelungen, danach nie neu");
        Assert.That(seite.Konsolenfehler, Has.Count.EqualTo(1), "der gescheiterte Versuch steht einmal in der Konsole");
        Assert.That(seite.Konsolenfehler[0], Does.Contain("Ansicht „details“ konnte nicht gezeichnet werden"));
    }

    [Test]
    public async Task K3_B0549_Wenn_mi_mit_Pfeilen_Pos1_und_Ende_waehlt_dann_umlaufend_fokussiert_mit_einem_Tab_Halt_und_Tab_in_die_Ansicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        await fenster.KlickeKarteAsync("Login reparieren");
        await ansichten.IstGewaehltAsync("Inhalt");
        Assert.That(await ansichten.TabHalteImMenueAsync(), Is.EqualTo(1));
        await ansichten.FokussiereAsync("Inhalt");

        foreach (var erwartet in new[] { "Zeiten", "Details", "Verlauf" })
        {
            await ansichten.DrueckeAsync("ArrowRight");
            await ansichten.IstGewaehltAsync(erwartet);
            await ansichten.FokusLiegtAufAsync(erwartet);
            Assert.That(await ansichten.FokusIstSichtbarAsync(), Is.True, $"Fokusring auf {erwartet}");
            Assert.That(await ansichten.TabHalteImMenueAsync(), Is.EqualTo(1));
        }

        await PruefeTasteAsync(ansichten, "ArrowRight", "Inhalt");
        await PruefeTasteAsync(ansichten, "ArrowLeft", "Verlauf");
        await PruefeTasteAsync(ansichten, "Home", "Inhalt");
        await PruefeTasteAsync(ansichten, "End", "Verlauf");
        await PruefeTasteAsync(ansichten, "ArrowLeft", "Details");
        foreach (var taste in new[] { "ArrowUp", "ArrowDown", "x", "Enter" })
        {
            await PruefeTasteAsync(ansichten, taste, "Details");
        }

        await ansichten.DrueckeAsync("Tab");
        Assert.That(await ansichten.FokusortAsync(), Is.EqualTo("Bereich:Details"), "Tab führt in die gezeigte Ansicht (reiner Text: der Bereich)");
        await ansichten.DrueckeAsync("Shift+Tab");
        await ansichten.FokusLiegtAufAsync("Details");

        await PruefeTasteAsync(ansichten, "Home", "Inhalt");
        await ansichten.DrueckeAsync("Tab");
        Assert.That(await ansichten.FokusortAsync(), Does.StartWith("in:Inhalt"), "Tab führt zum ersten Bedienelement im Inhalt");
        await ansichten.DrueckeAsync("Shift+Tab");
        await ansichten.FokusLiegtAufAsync("Inhalt");

        await PruefeTasteAsync(ansichten, "End", "Verlauf");
        await ansichten.DrueckeAsync("Tab");
        Assert.That(await ansichten.FokusortAsync(), Is.EqualTo("Bereich:Verlauf"));
        await ansichten.DrueckeAsync("Tab");
        Assert.That(await ansichten.FokusortAsync(), Is.EqualTo("anderes"), "Tab am letzten sichtbaren Ziel springt an den Anfang des Fensters");
        await ansichten.DrueckeAsync("Shift+Tab");
        Assert.That(await ansichten.FokusortAsync(), Is.EqualTo("Bereich:Verlauf"), "Umschalt+Tab am ersten Ziel springt zum letzten sichtbaren");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    private static async Task PruefeTasteAsync(Ansichtsmenue ansichten, string taste, string erwartet)
    {
        await ansichten.DrueckeAsync(taste);
        await ansichten.IstGewaehltAsync(erwartet);
        await ansichten.FokusLiegtAufAsync(erwartet);
        Assert.That(await ansichten.FokusIstSichtbarAsync(), Is.True, $"Fokusring nach {taste}");
    }

    public enum Schliessweg
    {
        Escape,
        Kreuz,
        Zurueck
    }

    [TestCase(Schliessweg.Escape)]
    [TestCase(Schliessweg.Kreuz)]
    [TestCase(Schliessweg.Zurueck)]
    public async Task K4_B0550_Wenn_mi_mit_Entwurf_wechselt_bleibt_er_und_Schliessen_aus_Zeiten_zeigt_Inhalt_mit_Rueckfrage(Schliessweg weg)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        var beschreibung = seite.Beschreibung;
        await fenster.KlickeKarteAsync("Login reparieren");
        await beschreibung.ZeigtStandAsync(1);
        seite.VergissApiAnfragen();

        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.HaengeAnAsync("Plan B");
        await ansichten.WaehleAsync("Zeiten");
        await ansichten.IstGewaehltAsync("Zeiten");
        await ansichten.WaehleAsync("Inhalt");
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Plan B"));

        await ansichten.WaehleAsync("Zeiten");
        await GeheWegAsync(fenster, weg);
        await fenster.IstOffenAsync();
        await ansichten.IstGewaehltAsync("Inhalt");
        await beschreibung.ZeigtRueckfrageAsync();
        await beschreibung.FokusLiegtAufAsync("Weiter bearbeiten");
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo("Plan B"));
        await seite.Boardsicht.AdresseEndetAufAsync($"#/board/entwicklung/aufgabe/{fall.Login}");

        await beschreibung.DrueckeAsync("Escape");
        await beschreibung.KeineRueckfrageAsync();
        await beschreibung.FokusLiegtImFeldAsync();
        await beschreibung.DrueckeAsync("Escape");
        await beschreibung.FokusLiegtAufDemStiftAsync();
        Assert.That(seite.ApiAnfragen.Where(Beschreibungsabschnitt.IstPatch), Is.Empty, "nichts gesendet");
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("1|<keine>|0"));

        await ansichten.WaehleAsync("Zeiten");
        await GeheWegAsync(fenster, weg);
        await fenster.IstZuAsync();
        await seite.Boardsicht.AdresseEndetAufAsync("#/board/entwicklung");
    }

    private static async Task GeheWegAsync(Aufgabenfenster fenster, Schliessweg weg)
    {
        switch (weg)
        {
            case Schliessweg.Escape:
                await fenster.DrueckeEscapeAsync();
                return;
            case Schliessweg.Kreuz:
                await fenster.KlickeSchliessenAsync();
                return;
            case Schliessweg.Zurueck:
                await fenster.ZurueckAsync();
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(weg), weg, "Unbekannter Weg.");
        }
    }

    [Test]
    public async Task K5_B0550_Wenn_sa_in_einer_zweiten_Sitzung_speichert_bleibt_Verlauf_gewaehlt_und_Oeffnen_Neuladen_beginnen_in_Inhalt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        var adresse = $"#/board/entwicklung/aufgabe/{fall.Login}";
        await ansichten.MeldeStandAnsichtAnAsync("zeiten", "Zeiten");
        await ansichten.MeldeStandAnsichtAnAsync("details", "Details");
        await fenster.KlickeKarteAsync("Login reparieren");
        await seite.Beschreibung.ZeigtStandAsync(1);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await ansichten.WaehleAsync("Zeiten");
        await ansichten.BereichZeigtAsync("Zeiten", "Stand: ");
        await ansichten.WaehleAsync("Verlauf");
        await ansichten.FokusLiegtAufAsync("Verlauf");

        await using (var sa = await fall.GegebenDerSuperadminImFensterAsync(fall.Login))
        {
            await sa.Beschreibung.ZeigtStandAsync(1);
            await sa.Beschreibung.WaehleDenStiftAsync();
            await sa.Beschreibung.HaengeAnAsync("Neu von sa");
            await sa.Beschreibung.DrueckeAsync("Control+Enter");
            await sa.Beschreibung.ZeigtStandAsync(2);
        }

        await seite.Beschreibung.ZeigtStandAsync(2);
        await ansichten.IstGewaehltAsync("Verlauf");
        await ansichten.FokusLiegtAufAsync("Verlauf");
        await ansichten.WaehleAsync("Zeiten");
        await ansichten.BereichZeigtAsync("Zeiten", "Stand: Neu von sa");
        await ansichten.WaehleAsync("Details");
        await ansichten.BereichZeigtAsync("Details", "Stand: Neu von sa");
        await ansichten.WaehleAsync("Inhalt");
        Assert.That(await seite.Beschreibung.LesetextAsync(), Is.EqualTo("Neu von sa"));
        await seite.Boardsicht.AdresseEndetAufAsync(adresse);

        await ansichten.WaehleAsync("Verlauf");
        await fenster.KlickeSchliessenAsync();
        await fenster.KlickeKarteAsync("Login reparieren");
        await ansichten.IstGewaehltAsync("Inhalt");
        await seite.Boardsicht.AdresseEndetAufAsync(adresse);

        await ansichten.WaehleAsync("Verlauf");
        await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Rechnung)[1..]);
        await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await ansichten.IstGewaehltAsync("Inhalt");
        await seite.Boardsicht.AdresseEndetAufAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");

        await ansichten.WaehleAsync("Verlauf");
        await seite.NeuLadenAsync();
        await fenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await ansichten.IstGewaehltAsync("Inhalt");
        await seite.Boardsicht.AdresseEndetAufAsync($"#/board/entwicklung/aufgabe/{fall.Rechnung}");

        await ansichten.WaehleAsync("Verlauf");
        await fenster.LasseDasLesenScheiternAsync(Leseausfall.Serverfehler);
        await seite.OeffneHashAsync(adresse);
        await fenster.ZeigtLesefehlerAsync();
        await fenster.HebeDieUmleitungAufAsync();
        await fenster.KlickeErneutVersuchenAsync();
        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        await ansichten.IstGewaehltAsync("Inhalt");
        await seite.Boardsicht.AdresseEndetAufAsync(adresse);
    }

    public static IEnumerable<TestCaseData> Breiten()
    {
        foreach (var breite in new[] { 320, 360 })
        {
            foreach (var dunkel in new[] { false, true })
            {
                yield return new TestCaseData(breite, dunkel).SetName($"K6_B0552_{breite}px_{(dunkel ? "dunkel" : "hell")}");
            }
        }
    }

    [TestCaseSource(nameof(Breiten))]
    public async Task K6_B0552_Bei_schmaler_Breite_liegt_der_gewaehlte_Reiter_im_Band_nur_das_Band_scrollt_und_Reiter_sind_48_Pixel_hoch(int breite,
        bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(new Darstellung(IstTouch: true, IstDunkel: dunkel));
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        await fenster.SetzeBreiteAsync(breite);
        await fenster.KlickeKarteAsync("Login reparieren");
        await ansichten.IstGewaehltAsync("Inhalt");
        await ansichten.FokussiereAsync("Inhalt");

        await PruefeSchmaleLageAsync(ansichten);
        foreach (var erwartet in new[] { "Zeiten", "Details", "Verlauf" })
        {
            await ansichten.DrueckeAsync("ArrowRight");
            await ansichten.IstGewaehltAsync(erwartet);
            await PruefeSchmaleLageAsync(ansichten);
        }

        await ansichten.DrueckeAsync("Home");
        await PruefeSchmaleLageAsync(ansichten);
    }

    public static IEnumerable<TestCaseData> BreitenM1() =>
        Breiten().Select(fall => new TestCaseData(fall.Arguments).SetName(fall.TestName!.Replace("K6_B0552", "M1")));

    // UX M1 (WCAG 2.4.11): das haftende Band darf den Tastaturfokus nicht verdecken; Probe wörtlich aus dem Bericht des UX-Reviews.
    [TestCaseSource(nameof(BreitenM1))]
    public async Task M1_Beim_Rueckwaerts_tabben_in_langem_Inhalt_liegt_der_Spaltenknopf_vollstaendig_unter_dem_Band(int breite, bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Rechnung, LangeBeschreibung);
        await using var seite = await fall.GegebenMiImBrowserAsync(new Darstellung(IstTouch: true, IstDunkel: dunkel));
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        await fenster.SetzeBreiteAsync(breite, 530);
        await fenster.KlickeKarteAsync("Rechnung prüfen");
        await ansichten.IstGewaehltAsync("Inhalt");

        await ansichten.TabbeZumLinkUndZurueckZumSpaltenknopfAsync("Ende");

        Assert.That(await ansichten.FokusLiegtFreiVomBandAsync(), Is.EqualTo("frei"), "Beschriftung und Fokusring unterhalb des Bands");
    }

    private static string LangeBeschreibung => "[Anfang](https://example.org/anfang)\n\n"
        + string.Join("\n\n", Enumerable.Range(1, 45).Select(nummer => $"Absatz {nummer} mit etwas Text, damit der Inhalt über das Fenster hinaus wächst."))
        + "\n\n[Ende](https://example.org/ende)";

    private static async Task PruefeSchmaleLageAsync(Ansichtsmenue ansichten)
    {
        Assert.That(await ansichten.LageImBandAsync(), Is.EqualTo("ganz|band scrollt|fenster fest"));
        Assert.That(await ansichten.KleinsteReiterhoeheAsync(), Is.GreaterThanOrEqualTo(48));
        var kontraste = await ansichten.KontrasteAsync();
        Assert.That(kontraste[0], Is.GreaterThanOrEqualTo(4.5), "Reitertext");
        Assert.That(kontraste[1], Is.GreaterThanOrEqualTo(3.0), "Markierung des gewählten Reiters");
    }

    [Test]
    public async Task B0552_Mit_sieben_Ansichten_bei_320_Pixeln_holt_Ende_und_Pos1_den_Reiter_ins_Band()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(new Darstellung(IstTouch: true, IstDunkel: false));
        var fenster = seite.Aufgabenfenster;
        var ansichten = seite.Ansichten;
        await ansichten.MeldeLeereAnsichtAnAsync("kosten", "Kosten");
        await ansichten.MeldeLeereAnsichtAnAsync("commits", "Commits");
        await ansichten.MeldeLeereAnsichtAnAsync("laeufe", "Läufe");
        await ansichten.ErgaenzeDieAnsichtenDerAntwortAsync("kosten", "commits", "laeufe");
        await fenster.SetzeBreiteAsync(320);
        await fenster.KlickeKarteAsync("Login reparieren");

        await fenster.ZeigtKopfAsync("#1", "Login reparieren");
        Assert.That(await ansichten.ReiterAsync(), Is.EqualTo(new[] { "Inhalt", "Zeiten", "Details", "Kosten", "Commits", "Läufe", "Verlauf" }));
        await ansichten.FokussiereAsync("Inhalt");
        await ansichten.DrueckeAsync("End");
        await ansichten.IstGewaehltAsync("Verlauf");
        Assert.That(await ansichten.LageImBandAsync(), Is.EqualTo("ganz|band scrollt|fenster fest"));
        await ansichten.DrueckeAsync("ArrowLeft");
        await ansichten.DrueckeAsync("ArrowLeft");
        await ansichten.IstGewaehltAsync("Commits");
        Assert.That(await ansichten.LageImBandAsync(), Is.EqualTo("ganz|band scrollt|fenster fest"));
        await ansichten.DrueckeAsync("Home");
        await ansichten.IstGewaehltAsync("Inhalt");
        Assert.That(await ansichten.LageImBandAsync(), Is.EqualTo("ganz|band scrollt|fenster fest"));
        await ansichten.WaehleAsync("Details");
        await ansichten.WaehleAsync("Läufe");
        await ansichten.IstGewaehltAsync("Läufe");
        Assert.That(await ansichten.LageImBandAsync(), Is.EqualTo("ganz|band scrollt|fenster fest"));
    }

    // Pure Auswahl (B0547), in einer Seite abgetastet: (Liste der Antwort als JSON, angemeldete Module, erwartete Einträge „name:titel“).
    private static IReadOnlyList<(string Fall, string Antwort, string[] Angemeldet, string Erwartet)> Auswahlfaelle =>
    [
        ("Reihenfolge und Titel", "[\"inhalt\",\"zeiten\",\"details\",\"verlauf\"]", ["inhalt", "zeiten", "details", "verlauf"],
            "inhalt:T-inhalt,zeiten:T-zeiten,details:T-details,verlauf:T-verlauf"),
        ("Reihenfolge aus der Antwort, nicht aus der Anmeldung", "[\"inhalt\",\"zeiten\",\"details\",\"verlauf\"]",
            ["verlauf", "zeiten", "inhalt", "details"], "inhalt:T-inhalt,zeiten:T-zeiten,details:T-details,verlauf:T-verlauf"),
        ("Name ohne Modul fehlt", "[\"inhalt\",\"commits\",\"verlauf\"]", ["inhalt", "zeiten", "details", "verlauf"], "inhalt:T-inhalt,verlauf:T-verlauf"),
        ("Unbekannte Namen fehlen, doppelte einmal", "[\"inhalt\",\"<img src=x>\",\"__proto__\",\"constructor\",\"toString\",\"zeiten\",\"zeiten\"]",
            ["inhalt", "zeiten"], "inhalt:T-inhalt,zeiten:T-zeiten"),
        ("Angemeldet, aber nicht genannt, fehlt", "[\"inhalt\",\"zeiten\"]", ["inhalt", "zeiten", "details"], "inhalt:T-inhalt,zeiten:T-zeiten"),
        ("Ohne Liste steht Inhalt", "null", ["inhalt", "zeiten"], "inhalt:T-inhalt"),
        ("Text statt Liste", "\"inhalt,zeiten\"", ["inhalt", "zeiten"], "inhalt:T-inhalt"),
        ("Listenähnliches Objekt", "{\"0\":\"zeiten\",\"length\":1}", ["inhalt", "zeiten"], "inhalt:T-inhalt"),
        ("Ohne inhalt steht Inhalt zuerst", "[\"verlauf\",\"zeiten\"]", ["inhalt", "zeiten", "verlauf"], "inhalt:T-inhalt,verlauf:T-verlauf,zeiten:T-zeiten"),
        ("Inhalt immer zuerst", "[\"verlauf\",\"inhalt\"]", ["inhalt", "verlauf"], "inhalt:T-inhalt,verlauf:T-verlauf"),
        ("Nur Texte sind Namen", "[1,{\"name\":\"zeiten\"},[\"zeiten\"],\"zeiten\"]", ["inhalt", "zeiten"], "inhalt:T-inhalt,zeiten:T-zeiten")
    ];

    [Test]
    public async Task B0547_Angebotene_Ansichten_folgen_der_Antwort_nur_mit_Modul_ohne_Doppel_und_Inhalt_immer_zuerst()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();

        var ergebnisse = new List<string>();
        foreach (var auswahl in Auswahlfaelle)
        {
            ergebnisse.Add(auswahl.Fall + " → " + await seite.Ansichten.AngeboteneAnsichtenAsync(auswahl.Antwort, auswahl.Angemeldet));
        }

        Assert.That(ergebnisse, Is.EqualTo(Auswahlfaelle.Select(auswahl => auswahl.Fall + " → " + auswahl.Erwartet)));
    }
}
