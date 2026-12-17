using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit zu #104 (R00051 K4–K6): Befunde B1–B7 des Code-Reviews, Muss 1–6 des UX-Reviews und F8 der Sicherheitsprüfung. Jeder Fall
// bedient die Oberfläche; Antworten stellt der Treiber (Verzögerung, älterer Stand, Fehlerstatus), der Server schreibt echt.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabenNacharbeitImBrowserTests
{
    private const string OhneRecht = "Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.";
    private const string Unbestaetigt = "Das Speichern konnte nicht bestätigt werden. Die Sendereihe ist angehalten.";

    // B1: Ein Nachlesen, das vor der eigenen Schreibantwort begann, darf nach ihr nichts zurückdrehen (hier: Haken von A).
    [Test]
    public async Task B1_Wenn_eine_vor_der_eigenen_Antwort_begonnene_Lesung_spaet_eintrifft_dann_bleibt_der_Haken_und_das_neueste_Lesen_folgt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        var b = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"), 201, "B", false, 1));
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(2);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        var halter = await seite.SteuereDieLeseantwortenAsync();
        await teilaufgaben.BeobachteAsync(0);

        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, b, "{\"erledigt\":true}"), 200, "B", true, 2);
        await halter.WarteAufAsync(1);
        await teilaufgaben.KlickeKaestchenAsync("A");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 1);
        await teilaufgaben.ZaehlerZeigtAsync("1/2");

        halter.Gib();
        await halter.WarteAufAsync(1);
        await Task.Delay(300);
        Assert.That(await teilaufgaben.ErledigtAsync(), Is.EqualTo(new[] { true, false }), "die ältere Lesung dreht den eigenen Haken nicht zurück");
        await teilaufgaben.ZaehlerZeigtAsync("1/2");

        halter.LasseAbJetztDurch();
        await WarteBisAsync(async () => (await teilaufgaben.ErledigtAsync()).SequenceEqual([true, true]));
        await teilaufgaben.ZaehlerZeigtAsync("2/2");
    }

    // B1, Aufgabenstand: dieselbe Reihenfolge an der Beschreibung (eigener Stand 2, ältere Lesung mit Stand 1).
    [Test]
    public async Task B1_Wenn_nach_dem_eigenen_Speichern_eine_aeltere_Lesung_eintrifft_dann_bleibt_die_eigene_Beschreibung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1));
        await fall.GegebenDieBeschreibungAsync(fall.Rechnung, "## Plan");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var beschreibung = seite.Beschreibung;
        await seite.Teilaufgaben.ZeigtAnzahlAsync(1);
        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.WarteBisDerStromOffenIstAsync();
        var halter = await seite.SteuereDieLeseantwortenAsync();

        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, a, "{\"erledigt\":true}"), 200, "A", true, 2);
        await halter.WarteAufAsync(1);
        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.FuegeEinAsync("Meine Fassung");
        await beschreibung.DrueckeAsync("Control+Enter");
        await beschreibung.ZeigtStandAsync(3);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Meine Fassung"));

        halter.Gib();
        await halter.WarteAufAsync(1);
        await Task.Delay(300);
        Assert.That(await beschreibung.LesetextAsync(), Is.EqualTo("Meine Fassung"), "die ältere Lesung (Stand 2) überschreibt Stand 3 nicht");
        await beschreibung.ZeigtStandAsync(3);
        halter.LasseAbJetztDurch();
    }

    // B2: 409, danach scheitert das Nachlesen mit 503 — Entwurf und Meldung bleiben, nach Erholung entscheidet der Konflikt, nichts wird blind überschrieben.
    [Test]
    public async Task B2_Wenn_nach_409_das_Nachlesen_scheitert_dann_bleibt_der_Entwurf_mit_Meldung_und_nach_Erholung_gilt_der_Konflikt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1));
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await teilaufgaben.KlickeStiftAsync("A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Meine Fassung");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, a, "{\"text\":\"Neuer Text\"}"), 200, "Neuer Text", false, 2);
        await teilaufgaben.ZeigtHinweisAsync("Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.");
        var halter = await seite.SteuereDieLeseantwortenAsync(haelt: false, fehlerstatus: 503);
        await teilaufgaben.BeobachteAsync(0);

        await teilaufgaben.DrueckeAsync("Enter");

        await teilaufgaben.ZeigtMeldungAsync(Unbestaetigt);
        await teilaufgaben.ZeigtKnopfAsync("Erneut versuchen");
        Assert.That(await teilaufgaben.EditorwertAsync(), Is.EqualTo("Meine Fassung"), "der Entwurf bleibt");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|Neuer Text|0|2"), "nichts überschrieben");

        halter.AntworteAbJetztMit(null);
        halter.LasseAbJetztDurch();
        await teilaufgaben.KlickeAsync("Erneut versuchen");
        await teilaufgaben.ZeigtTextAsync("Aktuell: Neuer Text");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|Neuer Text|0|2"), "der Konflikt entscheidet, kein blindes Überschreiben");
        await teilaufgaben.KlickeAsync("Meine Fassung speichern");
        await WarteBisAsync(async () => (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Contains("|Meine Fassung|0|3"));
    }

    // B2 (Anlage): dieselbe Klasse bei 409 auf der Anlage und scheiterndem Nachlesen.
    [Test]
    public async Task B2_Wenn_nach_409_auf_eine_Anlage_das_Nachlesen_scheitert_dann_haelt_die_Reihe_mit_Meldung_an_und_Erneut_versuchen_bestaetigt_die_Zeile()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        var halter = await seite.SteuereDieLeseantwortenAsync(haelt: false, fehlerstatus: 503);
        await teilaufgaben.BeobachteAsync(0, async (methode, nummer, koerper) =>
        {
            if (nummer != 1)
            {
                return null;
            }

            // Der Server legt an, die Antwort kommt nie an; die Wiederholung wäre 200, hier folgt eine erfundene 409 über den Treiber nicht — echt bleibt die Reihe stehen.
            var anlage = JsonDocument.Parse(koerper!).RootElement;
            await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, anlage.GetProperty("text").GetString()!, Guid.Parse(anlage.GetProperty("id").GetString()!));
            return Teilaufgabenausgang.Konflikt;
        });

        await teilaufgaben.LegeAnAsync("A");

        await teilaufgaben.ZeigtMeldungAsync(Unbestaetigt);
        await teilaufgaben.ZeigtKnopfAsync("Erneut versuchen");
        halter.LasseAbJetztDurch();
        await teilaufgaben.BeobachteAsync(0);
        await teilaufgaben.KlickeAsync("Erneut versuchen");
        await WarteBisAsync(async () => (await teilaufgaben.ZeilenstaendeAsync()).All(string.IsNullOrEmpty));
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A" }));
    }

    // B3: Verwerfen nach einer gescheiterten Textaktion — auch mit Esc — sendet den Text nie wieder.
    [TestCase("Verwerfen")]
    [TestCase("Escape")]
    public async Task B3_Wenn_der_Entwurf_nach_503_verworfen_wird_dann_geht_der_Text_nie_wieder_an_den_Server(string weg)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await teilaufgaben.BeobachteAsync(0, (_, _, _) => Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.Serverfehler));
        await teilaufgaben.KlickeStiftAsync("A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Verworfener Text");
        await teilaufgaben.DrueckeAsync("Enter");
        await teilaufgaben.ZeigtMeldungAsync(Unbestaetigt);
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.EqualTo(1));

        if (weg == "Escape")
        {
            await teilaufgaben.DrueckeAsync("Escape");
        }
        else
        {
            await teilaufgaben.KlickeAsync("Verwerfen");
        }

        await teilaufgaben.KeinEditorAsync();
        await teilaufgaben.KeinKnopfAsync("Erneut versuchen");
        await Task.Delay(700);
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.EqualTo(1), "nach dem Verwerfen geht kein zweiter Versuch an den Server");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Not.Contain("Verworfener Text"));
        await teilaufgaben.FokusIstAsync("stift@A");
    }

    // B3, Variante: der Text wartet hinter einer noch laufenden Konfliktklärung; wer verwirft und neu öffnet, bekommt den alten Text nicht gesendet
    // und keine Konfliktwahl für den neuen Entwurf (die zweite Sitzung ändert nur den Haken oder auch den Text).
    [TestCase("{\"erledigt\":true}", false)]
    [TestCase("{\"text\":\"Anderer Text\"}", true)]
    public async Task B3_Wenn_waehrend_der_Konfliktklaerung_verworfen_und_neu_geoeffnet_wird_dann_geht_der_verworfene_Text_nicht_noch_einmal_hinaus(string aenderung, bool textGeaendert)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1));
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await teilaufgaben.KlickeStiftAsync("A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Verworfener Text");
        Assert.That((await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, a, aenderung)).Status, Is.EqualTo(200));
        await teilaufgaben.ZeigtHinweisAsync("Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.");
        var halter = await seite.SteuereDieLeseantwortenAsync();
        await teilaufgaben.BeobachteAsync(0);

        await teilaufgaben.DrueckeAsync("Enter");
        await halter.WarteAufAsync(1);
        await teilaufgaben.KlickeAsync("Verwerfen");
        await teilaufgaben.KlickeStiftAsync(textGeaendert ? "Anderer Text" : "A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Neuer Entwurf");
        halter.LasseAbJetztDurch();
        await teilaufgaben.LasseDieSeiteLeerlaufenAsync();
        await WarteBisAsync(() => teilaufgaben.Schreibkoerper().Count >= 1);
        await Task.Delay(500);
        await teilaufgaben.LasseDieSeiteLeerlaufenAsync();

        Assert.That(teilaufgaben.Schreibkoerper().Count(koerper => koerper.Contains("Verworfener Text")), Is.EqualTo(1), "der verworfene Text ging nur den einen Weg hinaus");
        Assert.That(teilaufgaben.Schreibkoerper(), Has.Count.EqualTo(1));
        Assert.That(await teilaufgaben.EditorwertAsync(), Is.EqualTo("Neuer Entwurf"));
        await teilaufgaben.ZeigtKnopfAsync("Speichern");
        await teilaufgaben.KeinKnopfAsync("Neu laden");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Not.Contain("Verworfener Text").And.Not.Contain("Neuer Entwurf"));
        Assert.That(textGeaendert, Is.EqualTo((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Contains("|Anderer Text|")));
    }

    // B4: Wortlaut und Rohtext bleiben nach der Abweisung am Feld stehen — 403 (Lesefassung mit Entwurf) und die beiden 404.
    [TestCase(Teilaufgabenausgang.RechtFehlt, OhneRecht + " Dein Entwurf bleibt erhalten.")]
    [TestCase(Teilaufgabenausgang.AufgabeWeg, "Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.")]
    [TestCase(Teilaufgabenausgang.TeilaufgabeWeg, "Diese Teilaufgabe gibt es nicht mehr. Dein Entwurf bleibt erhalten.")]
    public async Task B4_Wenn_der_Server_das_Speichern_des_Textes_abweist_dann_bleiben_Rohtext_und_Meldung_am_Feld_stehen(Teilaufgabenausgang ausgang, string wortlaut)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await teilaufgaben.KlickeStiftAsync("A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Mein **Rohtext**");
        await teilaufgaben.BeobachteAsync(0, (_, _, _) => Task.FromResult<Teilaufgabenausgang?>(ausgang));

        await teilaufgaben.DrueckeAsync("Enter");

        await teilaufgaben.ZeigtMeldungAsync(wortlaut);
        Assert.That(await teilaufgaben.EditorwertAsync(), Is.EqualTo("Mein **Rohtext**"), "der Rohtext bleibt lesbar im Feld");
        if (ausgang == Teilaufgabenausgang.RechtFehlt)
        {
            await teilaufgaben.KeinKnopfAsync("Speichern");
            await teilaufgaben.DrueckeAsync("Enter");
        }

        await Task.Delay(300);
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.EqualTo(1), "ohne Recht kein weiteres Speichern");
    }

    // B5: Eine Bewegung hinter eine abgewiesene Anlage entfällt mit Meldung an ihrer Zeile; der unabhängige Haken geht hinaus.
    [Test]
    public async Task B5_Wenn_die_Anlage_abgewiesen_wird_dann_entfaellt_die_Bewegung_dahinter_und_nur_der_unabhaengige_Haken_geht_hinaus()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await teilaufgaben.BeobachteAsync(600, (methode, nummer, _) =>
            Task.FromResult<Teilaufgabenausgang?>(nummer == 1 ? Teilaufgabenausgang.ZuViele : null));

        await teilaufgaben.LegeAnAsync("B");
        await teilaufgaben.FokussiereGriffAsync("A");
        await teilaufgaben.DrueckeAsync("Alt+ArrowDown");
        await teilaufgaben.KlickeKaestchenAsync("A");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 2);
        await teilaufgaben.ZeigtMeldungAnZeileAsync("A", "Das Verschieben wurde nicht gesendet, weil die Zeile, hinter die sie verschoben werden sollte, abgewiesen wurde.");
        await Task.Delay(800);

        var koerper = teilaufgaben.Schreibkoerper();
        Assert.That(koerper, Has.Count.EqualTo(2), string.Join("; ", koerper));
        Assert.That(koerper[0], Does.StartWith("POST"));
        Assert.That(koerper[1], Is.EqualTo("PATCH {\"erledigt\":true}"), "nur der unabhängige Haken");
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A" }));
    }

    // B6/UX 1: Speichern behält den Fokus am Auslöser, danach am Stift.
    [Test]
    public async Task B6_Wenn_Speichern_per_Tastatur_ausgeloest_wird_dann_bleibt_der_Fokus_waehrend_des_Sendens_am_Knopf_und_danach_am_Stift()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await teilaufgaben.BeobachteAsync(1500);
        await teilaufgaben.KlickeStiftAsync("A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("A2");
        await teilaufgaben.FokussiereKnopfAsync("Speichern");

        await teilaufgaben.DrueckeAsync("Enter");

        await teilaufgaben.ZeigtKnopfAsync("Speichern");
        await teilaufgaben.FokusIstAsync("speichern@A");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 1);
        await teilaufgaben.KeinEditorAsync();
        await teilaufgaben.FokusIstAsync("stift@A2");
    }

    // B6: Eine fremde Änderung zeichnet neu; der Fokus bleibt am selben vorhandenen Ziel (Link, Konfliktknopf), nie auf BODY.
    [Test]
    public async Task B6_Wenn_eine_Fremdaenderung_neu_zeichnet_dann_bleibt_der_Fokus_am_Link_und_am_Konfliktknopf()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "siehe [Doku](https://x.example)"), 201, "siehe [Doku](https://x.example)", false, 1));
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();

        await teilaufgaben.FokussiereLinkAsync("Doku");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Rechnung, "B"), 201, "B", false, 1);
        await teilaufgaben.ZeigtAnzahlAsync(2);
        await teilaufgaben.FokusIstAsync("a@siehe Doku (öffnet in einem neuen Tab)");

        await teilaufgaben.KlickeStiftBeiAnfangAsync("siehe");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Meine Fassung");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, a, "{\"text\":\"Neuer Text\"}"), 200, "Neuer Text", false, 2);
        await teilaufgaben.ZeigtHinweisAsync("Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.");
        await teilaufgaben.DrueckeAsync("Enter");
        await teilaufgaben.ZeigtTextAsync("Aktuell: Neuer Text");
        await teilaufgaben.FokussiereKnopfAsync("Meine Fassung speichern");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Rechnung, "C"), 201, "C", false, 1);
        await teilaufgaben.ZeigtAnzahlAsync(3);
        await teilaufgaben.FokusIstAsync("meinefassung@Neuer Text");
    }

    // B6/UX 2: „Erneut versuchen“ führt den Fokus an die betroffene Zeile, nicht an die erste.
    [Test]
    public async Task B6_Wenn_Erneut_versuchen_per_Tastatur_ausgeloest_wird_dann_liegt_der_Fokus_in_der_betroffenen_Zeile_B()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        var mi = await fall.MiAsync();
        await teilaufgaben.BeobachteAsync(300, async (methode, nummer, koerper) =>
        {
            if (nummer != 2)
            {
                return null;
            }

            var anlage = JsonDocument.Parse(koerper!).RootElement;
            await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, anlage.GetProperty("text").GetString()!, Guid.Parse(anlage.GetProperty("id").GetString()!));
            return Teilaufgabenausgang.Serverfehler;
        });
        await teilaufgaben.LegeAnAsync("A");
        await teilaufgaben.LegeAnAsync("B");
        await teilaufgaben.LegeAnAsync("C");
        await teilaufgaben.ZeigtKnopfAsync("Erneut versuchen");
        await teilaufgaben.FokussiereKnopfAsync("Erneut versuchen");

        await teilaufgaben.DrueckeAsync("Enter");

        await teilaufgaben.FokusIstAsync("stift@B");
        await WarteBisAsync(async () => (await teilaufgaben.ZeilenstaendeAsync()).All(string.IsNullOrEmpty));
        await teilaufgaben.FokusIstAsync("stift@B");
    }

    // B7: Das Kästchen ist als Fläche mindestens 24 px (Maus) bzw. 48 px (Touch) groß und vom Rand her treffbar.
    [Test]
    public async Task B7_Wenn_die_Zeile_gezeigt_wird_dann_ist_das_Kaestchen_mindestens_24_px_gross_und_am_Rand_treffbar()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        await seite.Teilaufgaben.ZeigtAnzahlAsync(1);

        var (breite, hoehe) = await seite.Teilaufgaben.KaestchenMassAsync("A");
        Assert.That((breite, hoehe), Is.GreaterThanOrEqualTo((24f, 24f)), "Maus: mindestens 24 × 24");
        await seite.Teilaufgaben.KlickeKaestchenAmRandAsync("A");
        await WarteBisAsync(async () => (await seite.Teilaufgaben.ErledigtAsync()).SequenceEqual([true]));
    }

    [TestCase(320)]
    [TestCase(360)]
    public async Task B7_Wenn_die_Zeile_per_Touch_gezeigt_wird_dann_ist_das_Kaestchen_mindestens_48_px_gross(int breite)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        await using var seite = await fall.GegebenMiPerTouchImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung));
        await seite.SetzeBreiteAsync(breite);
        await seite.Teilaufgaben.ZeigtAnzahlAsync(1);

        var (b, h) = await seite.Teilaufgaben.KaestchenMassAsync("A");
        Assert.That((b, h), Is.GreaterThanOrEqualTo((48f, 48f)), "Touch: mindestens 48 × 48");
    }

    // UX 3: Der Sendestatus steht mit Zeilenbezug in einer Live-Region.
    [Test]
    public async Task U3_Wenn_drei_Anlagen_gesendet_werden_dann_sagt_eine_Live_Region_Wird_gespeichert_und_Wartet_mit_dem_Zeilenbezug_an()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        await teilaufgaben.BeobachteAsync(2000);

        await teilaufgaben.LegeAnAsync("A");
        await teilaufgaben.LegeAnAsync("B");
        await teilaufgaben.LegeAnAsync("C");

        await teilaufgaben.SendeansageIstLiveRegionAsync();
        var ansage = await teilaufgaben.SendeansageAsync();
        Assert.That(ansage, Does.Contain("A: Wird gespeichert …").And.Contain("B: Wartet").And.Contain("C: Wartet"));
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 3);
        await WarteBisAsync(async () => (await teilaufgaben.SendeansageAsync()).Trim() == "");
    }

    // UX 4 (und F8): Eine abgewiesene Anlage bleibt mit Text und Meldung an ihrer Zeile; Feld und übrige Zeilen bleiben unberührt.
    [Test]
    public async Task U4_Wenn_B_abgewiesen_wird_waehrend_D_getippt_wird_dann_stehen_Meldung_und_Text_bei_B_C_laeuft_weiter_und_D_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        await teilaufgaben.BeobachteAsync(800, (methode, nummer, _) =>
            Task.FromResult<Teilaufgabenausgang?>(nummer == 2 ? Teilaufgabenausgang.ZuViele : null));
        await teilaufgaben.LegeAnAsync("A");
        await teilaufgaben.LegeAnAsync("B");
        await teilaufgaben.LegeAnAsync("C");
        await teilaufgaben.SchreibeAsync("D");

        await teilaufgaben.ZeigtMeldungAnZeileAsync("B", "Höchstens 100 Teilaufgaben. Die Liste ist voll.");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 3);
        await teilaufgaben.ZeigtZeilenstandAsync("C", "");

        Assert.That(await teilaufgaben.FeldwertAsync(), Is.EqualTo("D"), "das getippte D bleibt");
        await teilaufgaben.EingabemeldungIstVerborgenAsync();
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A", "C" }));
        Assert.That(await teilaufgaben.TexteAsync(), Is.EquivalentTo(new[] { "A", "C", "B" }), "B bleibt als abgewiesene Zeile sichtbar");
    }

    // F8 (Sicherheit): Ein 403 beim Anlegen zeigt den Wortlaut und erhält den Text.
    [Test]
    public async Task F8_Wenn_das_Anlegen_mit_403_abgewiesen_wird_dann_bleibt_die_Meldung_sichtbar_und_der_Text_erhalten()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        await teilaufgaben.BeobachteAsync(0, (_, _, _) => Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.RechtFehlt));

        await teilaufgaben.LegeAnAsync("Mein getippter Text");

        await teilaufgaben.ZeigtMeldungAnZeileAsync("Mein getippter Text", OhneRecht);
        await teilaufgaben.HatKeineEingabeAsync();
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.EqualTo(1));
    }

    // UX 5: Ein sichtbarer Knopf legt ohne Enter genau eine Zeile an (Touch 320 und 360 px, Ziel 48 px, innerhalb der Breite).
    [TestCase(320)]
    [TestCase(360)]
    public async Task U5_Wenn_das_Feld_per_Touch_ausgefuellt_ist_dann_legt_der_sichtbare_Knopf_ohne_Enter_genau_eine_Zeile_an(int breite)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiPerTouchImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung));
        await seite.SetzeBreiteAsync(breite);
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        await teilaufgaben.BeobachteAsync(0);
        await teilaufgaben.SchreibeInsEingabefeldAsync("Neu per Touch");

        var (knopfbreite, knopfhoehe, rechterRand) = await teilaufgaben.KnopfMassAsync("Anlegen");
        Assert.That((knopfbreite, knopfhoehe), Is.GreaterThanOrEqualTo((48f, 48f)), "Touch-Ziel");
        Assert.That(rechterRand, Is.GreaterThanOrEqualTo(0f), "der Knopf liegt innerhalb der Seitenbreite");
        await teilaufgaben.TippeKnopfAsync("Anlegen");

        await teilaufgaben.ZeigtAnzahlAsync(1);
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 1);
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.EqualTo(1), "genau eine Anlage");
        Assert.That(await teilaufgaben.FeldwertAsync(), Is.Empty);
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|Neu per Touch|"));
    }

    // UX 6 (WCAG 2.5.7): Ordnen geht auch per Tipp — Tipp am Griff zeigt „Nach oben“ und „Nach unten“.
    [TestCase(320)]
    [TestCase(360)]
    public async Task U6_Wenn_der_Griff_getippt_wird_dann_laesst_sich_B_per_Tipp_nach_oben_verschieben_und_die_Reihenfolge_bleibt_nach_Neuladen(int breite)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        foreach (var text in new[] { "A", "B", "C" })
        {
            AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, text), 201, text, false, 1);
        }

        await using var seite = await fall.GegebenMiPerTouchImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung));
        await seite.SetzeBreiteAsync(breite);
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtOrdnenhilfeAsync("Am Griff ziehen, den Griff antippen oder Alt+↑ / Alt+↓ drücken.");
        await teilaufgaben.ZeigtAnzahlAsync(3);
        await teilaufgaben.BeobachteAsync(0);

        await teilaufgaben.TippeGriffAsync("B");
        var (knopfbreite, knopfhoehe, _) = await teilaufgaben.KnopfMassAsync("Teilaufgabe B nach oben verschieben");
        Assert.That((knopfbreite, knopfhoehe), Is.GreaterThanOrEqualTo((48f, 48f)), "Touch-Ziel");
        await teilaufgaben.TippeKnopfAsync("Teilaufgabe B nach oben verschieben");

        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["B", "A", "C"]));
        await teilaufgaben.ZeigtAnsageAsync("B an Stelle 1 von 3");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 1);
        await teilaufgaben.TippeKnopfAsync("Teilaufgabe B nach unten verschieben");
        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["A", "B", "C"]));
        await teilaufgaben.TippeKnopfAsync("Teilaufgabe B nach unten verschieben");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 3);
        await seite.NeuLadenAsync();
        await teilaufgaben.ZeigtAnzahlAsync(3);
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A", "C", "B" }));
        Assert.That(teilaufgaben.Schreibkoerper(), Has.Count.EqualTo(3));
    }

    // UX 6, Gegenprobe: ein echtes Ziehen öffnet das Ordnenmenü nicht, und Esc schließt es, wenn es offen ist.
    [Test]
    public async Task U6_Wenn_gezogen_wird_dann_oeffnet_sich_das_Ordnenmenue_nicht_und_ein_Tipp_am_Griff_oeffnet_und_Esc_schliesst_es()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        foreach (var text in new[] { "A", "B", "C" })
        {
            AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, text), 201, text, false, 1);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(3);
        await teilaufgaben.BeobachteAsync(0);

        await teilaufgaben.ZieheAsync("C", "A", davor: true);
        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["C", "A", "B"]));
        await teilaufgaben.LasseDieSeiteLeerlaufenAsync();
        Assert.That(await teilaufgaben.ElementeAsync(".teilaufgaben-ordnen"), Is.Zero, "nach dem Ziehen ist kein Ordnenmenü offen");

        await teilaufgaben.KlickeGriffAsync("A");
        Assert.That(await teilaufgaben.ElementeAsync(".teilaufgaben-ordnen"), Is.EqualTo(1));
        await teilaufgaben.DrueckeAsync("Escape");
        Assert.That(await teilaufgaben.ElementeAsync(".teilaufgaben-ordnen"), Is.Zero);
        await seite.Aufgabenfenster.IstOffenAsync();
        await teilaufgaben.GriffIstFokussiertAsync("A");
    }

    public enum Schliessweg
    {
        Kreuz,
        Zurueck,
        Aufgabenwechsel
    }

    public enum Aktionsquelle
    {
        Anlagenreihe,
        Textentwurf
    }

    public enum Ausgangsklasse
    {
        Bestaetigt,
        Abgewiesen,
        RechtFehlt,
        Serverfehler,
        Netzabbruch
    }

    // Kreuzprodukt der Äquivalenzklassen (AI-Team/entwickler.md, „Formular in einem flüchtigen Behälter“): jeder Weg, der das Fenster verlässt × jede
    // Quelle ungesendeter Aktionen × jeder Ausgang des noch laufenden Aufrufs; ein neuer Weg oder Ausgang ist rot, bis er hier gedeckt ist.
    public static IEnumerable<TestCaseData> Schliessmatrix() =>
        from weg in Enum.GetValues<Schliessweg>()
        from quelle in Enum.GetValues<Aktionsquelle>()
        from ausgang in Enum.GetValues<Ausgangsklasse>()
        select new TestCaseData(weg, quelle, ausgang).SetName($"B0613_{weg}_{quelle}_{ausgang}");

    // B0613: Wer nach „Entwurf verwerfen“ den noch laufenden Aufruf zu Ende gehen lässt, sieht keinen weiteren Versand und keine Zeichnung der alten Aufgabe.
    [TestCaseSource(nameof(Schliessmatrix))]
    public async Task B0613_Wenn_das_Fenster_mit_ungesendeten_Aktionen_verlassen_und_verworfen_wird_dann_geht_nur_der_laufende_Aufruf_zu_Ende_und_nichts_wird_gezeichnet(
        Schliessweg weg, Aktionsquelle quelle, Ausgangsklasse ausgang)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "Eigene Zeile des Logins"), 201, "Eigene Zeile des Logins", false, 1);
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "Alte Zeile"), 201, "Alte Zeile", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync();
        await seite.Aufgabenfenster.KlickeKarteAsync("Rechnung prüfen");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Teilaufgabenausgang? gestellt = ausgang switch
        {
            Ausgangsklasse.Abgewiesen => Teilaufgabenausgang.ZuViele,
            Ausgangsklasse.RechtFehlt => Teilaufgabenausgang.RechtFehlt,
            Ausgangsklasse.Serverfehler => Teilaufgabenausgang.Serverfehler,
            Ausgangsklasse.Netzabbruch => Teilaufgabenausgang.Abbruch,
            _ => null
        };
        await teilaufgaben.BeobachteAsync(0, async (_, nummer, _) =>
        {
            if (nummer != 1)
            {
                return null;
            }

            await freigabe.Task;
            return gestellt;
        });

        if (quelle == Aktionsquelle.Anlagenreihe)
        {
            await teilaufgaben.LegeAnAsync("N1");
            await teilaufgaben.LegeAnAsync("N2");
            await teilaufgaben.LegeAnAsync("N3");
        }
        else
        {
            await teilaufgaben.KlickeStiftAsync("Alte Zeile");
            await teilaufgaben.SchreibeInsEditorfeldAsync("Neuer Text");
            await teilaufgaben.DrueckeAsync("Enter");
            await teilaufgaben.KlickeKaestchenAsync("Alte Zeile");
        }

        await WarteBisAsync(() => teilaufgaben.Anfragen.Any(anfrage => anfrage.Methode is "POST" or "PATCH"));
        await VerlasseAsync(seite, fall, weg);
        await teilaufgaben.ZeigtRueckfrageAsync("Ungesendete Änderungen gehen verloren.");
        await teilaufgaben.KlickeAsync("Entwurf verwerfen");
        try
        {
            if (weg == Schliessweg.Aufgabenwechsel)
            {
                await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
                await teilaufgaben.ZeigtTextAsync("Eigene Zeile des Logins");
            }
        }
        finally
        {
            freigabe.SetResult();
        }

        await WarteBisAsync(() => teilaufgaben.Beantwortet == 1);
        var hatHttpAntwort = ausgang != Ausgangsklasse.Netzabbruch;
        if (hatHttpAntwort)
        {
            await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 1);
        }

        await seite.Teilaufgaben.LasseDieSeiteLeerlaufenAsync();

        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.EqualTo(1), "nach dem Verwerfen geht nur der laufende Aufruf zu Ende, nichts Weiteres hinaus");
        if (weg == Schliessweg.Aufgabenwechsel)
        {
            Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "Eigene Zeile des Logins" }), "keine Zeichnung der alten Aufgabe in der neuen");
        }
        else
        {
            await seite.Aufgabenfenster.IstZuAsync();
        }

        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    private static async Task VerlasseAsync(Anmeldeseite seite, AufgabeLesen fall, Schliessweg weg)
    {
        switch (weg)
        {
            case Schliessweg.Kreuz:
                await seite.Aufgabenfenster.KlickeSchliessenAsync();
                return;
            case Schliessweg.Zurueck:
                await seite.Aufgabenfenster.ZurueckAsync();
                return;
            default:
                await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
                return;
        }
    }

    private static async Task WarteBisAsync(Func<bool> bedingung) => await WarteBisAsync(() => Task.FromResult(bedingung()));

    private static async Task WarteBisAsync(Func<Task<bool>> bedingung)
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < frist)
        {
            if (await bedingung())
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("Die erwartete Bedingung trat nicht innerhalb von 30 Sekunden ein.");
    }
}
