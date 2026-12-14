using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00047 K4–K6 im Browser: Hot Path (hinzufügen, entfernen, rückgängig) und Browser-Eigenes (Tastatur, Fokus, Ansage, Sendesperre,
// Fremdtext, Pfadbau); Zeilen der Angriffsmatrix I0108 (O, S, R) im Namen.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class HerkunftImBrowserTests
{
    // Fremdtext ohne Leerraum (Leerraum ist im Verweis verboten): würde er als HTML gelesen, liefe das Skript.
    private const string Markup = "\"><img/src=x/onerror=window.__x=1>";
    private const string Ungueltig = "Der Verweis braucht 1 bis 100 Zeichen und darf keine Leer-, Steuer- oder Formatzeichen enthalten.";

    [Test]
    public async Task K4_O1_O4_E3_E5_Wenn_mi_kd_waehlt_I0007_eingibt_und_Enter_drueckt_dann_genau_ein_PUT_Text_ohne_Link_und_jb_liest_nur()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await seite.Aufgabenfenster.IstOffenAsync();
        await herkunft.ZeigtLeerzustandAsync();

        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.FokusAufAuswahlAsync();
        Assert.That(await herkunft.AuswahlAsync(), Is.EqualTo(new[] { "Anwendung wählen", "gw — gitreviewA", "kd — kanbanD" }));
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeUndDrueckeEnterAsync("I0007");

        await herkunft.ZeigtAsync("kd:I0007");
        await herkunft.VerweisIstLeerUndFokussiertAsync();
        await herkunft.StatusAsync("Herkunft hinzugefügt.");
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007" }), "genau eine Änderung");
        Assert.That(await herkunft.ElementeAsync("a, [href]"), Is.Zero, "Text, kein Link");

        herkunft.VergissAnfragen();
        await herkunft.TippeUndDrueckeEnterAsync("I 0007");
        await herkunft.VerweisFehlerAsync(Ungueltig);
        Assert.That(await herkunft.VerweisAsync(), Is.EqualTo("I 0007"), "die Eingabe bleibt stehen");
        await herkunft.TippeUndDrueckeEnterAsync(new string('a', 101));
        await herkunft.VerweisFehlerAsync(Ungueltig);
        Assert.That(herkunft.SchreibendeAnfragen(), Is.Empty, "nichts gesendet");

        var tabelle = Regeltabelle();
        Assert.That(await herkunft.PruefeImBrowserAsync(tabelle.Select(zeile => zeile.Verweis).ToArray()), Is.EqualTo(tabelle.Select(zeile => zeile.Gueltig).ToArray()),
            "dieselbe Tabelle wie die Prüfregel des Servers (AufgabenherkunftspruefungTests)");

        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:" + Uri.EscapeDataString(Markup));
        await seite.LadeNeuAsync();
        await herkunft.ZeigtAsync("kd:" + Markup, "kd:I0007");
        Assert.That(await herkunft.ElementeAsync("img"), Is.Zero);
        Assert.That(await herkunft.SkriptLiefAsync(), Is.False);

        await using var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await jb.Herkunft.ZeigtAsync("kd:" + Markup, "kd:I0007");
        Assert.That(await jb.Herkunft.BedienelementeAsync(), Is.Zero, "nur lesen: kein Entfernen, kein Hinzufügen");
    }

    [Test]
    public async Task K5_S8_S9_Wenn_mi_per_Tastatur_entfernt_und_Rueckgaengig_waehlt_dann_Hinweis_ohne_Ablaufzeit_Fokus_auf_dem_naechsten_und_zurueck()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:R00014");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:I0007", "kd:R00014");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await herkunft.StelleDieUhrAsync();

        await herkunft.EntferneMitTastaturAsync("kd:I0007");

        await herkunft.ZeigtAsync("kd:R00014");
        await herkunft.FokusAufEntfernenAsync("kd:R00014");
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007" }));
        await herkunft.LasseDieZeitVergehenAsync(60_000);
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:9");
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await herkunft.ZeigtAsync("gw:9", "kd:I0007", "kd:R00014");
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        Assert.That(await herkunft.ErreicheRueckgaengigMitTabAsync(), Is.True, "per Tab im Fenster erreichbar");
        await herkunft.DrueckeAsync("Enter");

        await herkunft.ZeigtAsync("gw:9", "kd:I0007", "kd:R00014");
        await herkunft.FokusAufEntfernenAsync("kd:I0007");
        await herkunft.KeinHinweisAsync();
        await herkunft.StatusAsync("Herkunft wiederhergestellt.");
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[]
        {
            $"DELETE /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007", $"PUT /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007"
        }), "Rückgängig setzt nur das eine Element, nie die Liste von vorher (S8); inzwischen wieder gesetzt: ohne Dublette (S9)");

        await herkunft.EntferneMitTastaturAsync("kd:I0007");
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        Assert.That(await herkunft.ErreicheRueckgaengigMitTabAsync(), Is.True);
        await herkunft.DrueckeAsync("Escape");
        await herkunft.KeinHinweisAsync();
        await seite.Aufgabenfenster.IstOffenAsync();

        await herkunft.EntferneMitTastaturAsync("gw:9");
        await herkunft.HinweisAsync("Herkunft gw:9 entfernt.");
        await herkunft.EntferneMitTastaturAsync("kd:R00014");
        await herkunft.HinweisAsync("Herkunft kd:R00014 entfernt.");
        await herkunft.FokusAufHinzufuegenAsync();
        await herkunft.ZeigtLeerzustandAsync();
    }

    [TestCase(2)]
    [TestCase(5)]
    public async Task Wenn_fremde_Herkuenfte_waehrend_des_Nachlesens_hinzukommen_dann_genuegt_eine_Folgelesung_B0753(int anzahl)
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:R00014");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:R00014");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.BeobachteAufgabenmeldungenAsync(fall.Login);
        var halter = await seite.SteuereDieLeseantwortenDerAufgabeAsync(fall.Login);
        string[] fremdeHerkunft = ["gw:9", "kd:I0007", "kd:I0008", "kd:I0009", "kd:I0010"];
        try
        {
            await fall.GegebenDieHerkunftAsync(fall.Login, fremdeHerkunft[0]);
            await halter.WarteAufAsync(1);
            for (var index = 1; index < anzahl; index++)
            {
                await fall.GegebenDieHerkunftAsync(fall.Login, fremdeHerkunft[index]);
                await seite.WarteAufAufgabenmeldungenAsync(index + 1);
            }

            Assert.That(halter.Lesungen, Is.EqualTo(1), "Keine parallele Lesung trotz zugestellter Folgemeldungen");
            halter.LasseAbJetztDurch();
            await seite.WarteAufDasEndeDesNachlesensAsync();

            await herkunft.ZeigtAsync([.. fremdeHerkunft[..anzahl], "kd:R00014"]);
            Assert.That(halter.Lesungen, Is.EqualTo(2), "Eine Folgelesung für alle vorgemerkten Meldungen");
        }
        finally
        {
            halter.LasseAbJetztDurch();
        }
    }

    [Test]
    public async Task Wenn_Leseantworten_nicht_gehalten_werden_dann_liest_das_Fenster_nicht_oefter_als_gemeldet_wird_B0753()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:R00014");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:R00014");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.BeobachteAufgabenmeldungenAsync(fall.Login);
        var halter = await seite.SteuereDieLeseantwortenDerAufgabeAsync(fall.Login);
        halter.LasseAbJetztDurch();

        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:9");
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");

        await seite.WarteAufAufgabenmeldungenAsync(2);
        await seite.WarteAufDasEndeDesNachlesensAsync();
        await herkunft.ZeigtAsync("gw:9", "kd:I0007", "kd:R00014");
        Assert.That(halter.Lesungen, Is.InRange(1, 2));
    }

    [Test]
    public async Task Wenn_mi_waehrend_der_Folgelesung_die_Aufgabe_wechselt_dann_zeichnet_und_liest_das_alte_Fenster_nicht_mehr_B0753()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:R00014");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:R00014");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.BeobachteAufgabenmeldungenAsync(fall.Login);
        var halter = await seite.SteuereDieLeseantwortenDerAufgabeAsync(fall.Login);
        try
        {
            await fall.GegebenDieHerkunftAsync(fall.Login, "gw:9");
            await halter.WarteAufAsync(1);
            await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
            await seite.WarteAufAufgabenmeldungenAsync(2);
            halter.Gib();
            await halter.WarteAufAsync(1);
            await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0008");
            await seite.WarteAufAufgabenmeldungenAsync(3);

            await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Rechnung)[1..]);
            await seite.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
            halter.LasseAbJetztDurch();
            await seite.WarteAufDasEndeDesNachlesensAsync();

            await seite.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
            await herkunft.ZeigtLeerzustandAsync();
            Assert.That(halter.Lesungen, Is.EqualTo(2), "Die dritte Meldung gehört zur verlassenen Aufgabe");
        }
        finally
        {
            halter.LasseAbJetztDurch();
        }
    }

    [Test]
    public async Task K6_O7_Wenn_der_Server_2_Sekunden_braucht_dann_je_Handlung_genau_eine_Aenderung_gesperrte_Aktionen_und_keine_spaete_Antwort_nach_dem_Schliessen()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:R00014");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:R00014");
        await herkunft.VerzoegereAsync(2000);

        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeUndDrueckeEnterAsync("I0007");
        await herkunft.DrueckeAsync("Enter");
        Assert.That(await herkunft.IstGesperrtAsync("kd:R00014"), Is.True, "Entfernen während des Sendens gesperrt");
        await herkunft.KlickeEntfernenAsync("kd:R00014");
        await herkunft.StatusAsync("Herkunft wird hinzugefügt …");
        await herkunft.WarteAufAntwortAsync("PUT");
        await herkunft.ZeigtAsync("kd:I0007", "kd:R00014");
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007" }), "zweimal Enter, ein PUT");

        herkunft.VergissAnfragen();
        await herkunft.DrueckeAsync("Escape");
        await herkunft.EntferneMitTastaturAsync("kd:I0007");
        await herkunft.WarteAufAntwortAsync("DELETE");
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        await herkunft.KlickeRueckgaengigAsync();
        Assert.That(await herkunft.RueckgaengigIstGesperrtAsync(), Is.True);
        await herkunft.KlickeRueckgaengigAsync();
        await herkunft.StatusAsync("Herkunft wird wiederhergestellt …");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await herkunft.WarteAufAntwortAsync("PUT");
        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(await herkunft.ElementeAsync("*"), Is.Zero, "die späte Antwort zeichnet nichts in ein geschlossenes Fenster");
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[]
        {
            $"DELETE /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007", $"PUT /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007"
        }), "Rückgängig zweimal gewählt, eine Änderung");
        Assert.That(seite.Konsolenfehler, Is.Empty);
        await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Login)[1..]);
        await herkunft.ZeigtAsync("kd:I0007", "kd:R00014");
        await herkunft.KeinHinweisAsync();
    }

    [TestCase(403, "{\"fehler\":\"recht.fehlt\"}", "Du darfst die Herkunft dieser Aufgabe nicht mehr ändern.")]
    [TestCase(404, "{\"fehler\":\"aufgabe.nicht-gefunden\"}", "Die Aufgabe ist nicht mehr verfügbar.")]
    [TestCase(500, "{\"fehler\":\"server.fehler\"}", "Das Entfernen konnte nicht bestätigt werden.")]
    [TestCase(0, "", "Das Entfernen konnte nicht bestätigt werden.")]
    public async Task K6_Wenn_das_Entfernen_scheitert_dann_steht_eine_Meldung_und_danach_der_nachgelesene_Stand(int status, string koerper, string meldung)
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:I0007");
        await herkunft.BeantworteAsync("DELETE", status, koerper);
        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:9");

        await herkunft.EntferneMitTastaturAsync("kd:I0007");

        await herkunft.MeldungAsync(meldung);
        await herkunft.KeinHinweisAsync();
        await herkunft.ZeigtAsync("gw:9", "kd:I0007");
    }

    [Test]
    public async Task K6_B0545_Wenn_der_Superadmin_gw_9_setzt_waehrend_mi_tippt_dann_beide_Herkuenfte_Entwurf_bleibt_und_die_Beschreibung_speichert_ohne_Konflikt()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeUndDrueckeEnterAsync("I0007");
        await herkunft.ZeigtAsync("kd:I0007");
        await herkunft.TippeAsync("R0 014✓");

        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:9");

        await herkunft.ZeigtAsync("gw:9", "kd:I0007");
        await herkunft.StatusAsync("Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.");
        Assert.That(await herkunft.VerweisAsync(), Is.EqualTo("R0 014✓"), "Zeichen für Zeichen");
        await herkunft.DrueckeAsync("Escape");
        herkunft.VergissAnfragen();
        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Nach der Herkunft");
        await seite.Beschreibung.DrueckeAsync("Control+Enter");
        await seite.Beschreibung.WarteAufDieAntwortDesSpeichernsAsync();
        await seite.Beschreibung.FokusLiegtAufDemStiftAsync();
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PATCH /api/aufgaben/{fall.Login}" }), "gespeichert ohne 409 und ohne Wiederholung");
        Assert.That(await fall.BestandVonAsync(fall.Login), Does.StartWith("4|Nach der Herkunft|"));
    }

    // K6 wörtlich „eine folgende Titeländerung“ (Code-Review #108, Anmerkung 3): nach fremdem gw:9 speichert der Titel mit einem PATCH.
    [Test]
    public async Task K6_Wenn_der_Superadmin_gw_9_setzt_dann_speichert_die_folgende_Titelaenderung_von_mi_ohne_Konflikt()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:9");
        await herkunft.ZeigtAsync("gw:9");
        herkunft.VergissAnfragen();

        await seite.Felder.WaehleDenTitelstiftAsync();
        await seite.Felder.SchreibeTitelAsync("Titel neu");
        await seite.Felder.DrueckeAsync("Enter");

        await seite.Felder.TiteleditorIstZuAsync();
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Titel neu");
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PATCH /api/aufgaben/{fall.Login}" }), "ohne 409 und ohne Wiederholung");
    }

    [Test]
    public async Task K6_Wenn_kein_Ereignisstrom_meldet_dann_traegt_die_eigene_Antwort_den_Stand_und_die_Beschreibung_speichert_mit_einem_PATCH()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.SperreDenStromAsync();
        await seite.LadeNeuAsync();
        await herkunft.ZeigtLeerzustandAsync();
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeUndDrueckeEnterAsync("I0007");
        await herkunft.ZeigtAsync("kd:I0007");
        await herkunft.DrueckeAsync("Escape");
        herkunft.VergissAnfragen();

        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Nach der Herkunft");
        await seite.Beschreibung.DrueckeAsync("Control+Enter");
        await seite.Beschreibung.WarteAufDieAntwortDesSpeichernsAsync();
        await seite.Beschreibung.FokusLiegtAufDemStiftAsync();

        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PATCH /api/aufgaben/{fall.Login}" }), "Stand 2 aus der Antwort des PUT, kein 409");
        Assert.That(await fall.BestandVonAsync(fall.Login), Does.StartWith("3|Nach der Herkunft|"));
    }

    // Abgleich mit #100: die eigene Antwort erreicht auch die Ansichten — eine schon gezeichnete über `beiNeuemStand`, eine erst danach
    // gewählte zeichnet mit dem neuen Stand.
    [Test]
    public async Task K6_Wenn_kein_Ereignisstrom_meldet_dann_bekommen_gezeichnete_und_spaeter_gewaehlte_Ansichten_den_Stand_der_eigenen_Antwort()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var herkunft = seite.Herkunft;
        var ansichten = seite.Ansichten;
        await herkunft.SperreDenStromAsync();
        await seite.LadeNeuAsync();
        await ansichten.MeldeVersionsAnsichtAnAsync("zeiten", "Zeiten");
        await ansichten.MeldeVersionsAnsichtAnAsync("details", "Details");
        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await herkunft.ZeigtLeerzustandAsync();
        await ansichten.WaehleAsync("Zeiten");
        await ansichten.BereichZeigtAsync("Zeiten", "Version: 1");
        await ansichten.WaehleAsync("Inhalt");

        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeUndDrueckeEnterAsync("I0007");
        await herkunft.ZeigtAsync("kd:I0007");

        await ansichten.WaehleAsync("Zeiten");
        await ansichten.BereichZeigtAsync("Zeiten", "Version: 2");
        await ansichten.WaehleAsync("Details");
        await ansichten.BereichZeigtAsync("Details", "Version: 2");
    }

    [Test]
    public async Task O3_Wenn_ein_gespeicherter_Verweis_wie_ein_Pfad_aussieht_dann_schreiben_Entfernen_und_Rueckgaengig_nur_an_genau_dieses_Element()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        string[] verweise = ["x/../../../../benutzer/jb", "x/../../../../anwendungen/gw", "%2e%2e/%2e%2e/%2e%2e/%2e%2e/benutzer/jb", "..", "a?b", "a#b", "%41"];
        foreach (var verweis in verweise)
        {
            await fall.GegebenDieHerkunftAsync(fall.Login, "kd:" + Uri.EscapeDataString(verweis));
        }

        await using var seite = await fall.GegebenDerSuperadminImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync(verweise.Select(verweis => "kd:" + verweis).Order(StringComparer.Ordinal).ToArray());

        foreach (var verweis in verweise)
        {
            await herkunft.EntferneMitTastaturAsync("kd:" + verweis);
            await herkunft.HinweisAsync($"Herkunft kd:{verweis} entfernt.");
            await herkunft.KlickeRueckgaengigAsync();
            await herkunft.KeinHinweisAsync();
        }

        var erwartet = verweise.SelectMany(verweis =>
        {
            var weg = $"/api/aufgaben/{fall.Login}/herkunft/" + Uri.EscapeDataString("kd:" + verweis);
            return new[] { "DELETE " + weg, "PUT " + weg };
        });
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(erwartet), "nie /api/benutzer/… oder /api/anwendungen/…");
        Assert.That((await fall.WennDieAnwendungEntferntWirdAsync(fall.Superadmin, "zz")).Status, Is.EqualTo(404), "Positivkontrolle des Registers");
        Assert.That(await fall.HerkunftsbestandVonAsync(fall.Login), Does.StartWith($"{1 + 2 * verweise.Length + verweise.Length}|{verweise.Length}|"));
    }

    [Test]
    public async Task R6_Wenn_der_Superadmin_eine_Anwendung_in_Gebrauch_entfernen_will_dann_bleibt_sie_mit_der_Meldung_als_Text_in_ihrer_Zeile()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        const string feindlicherName = "<img src=x onerror=\"window.__x=1\">";
        await fall.GegebenDieAnwendungAsync("xs", feindlicherName);
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await fall.GegebenDieHerkunftAsync(fall.Login, "xs:1");
        await fall.GegebenDieHerkunftAsync(fall.Rechnung, "xs:2");
        await using var seite = await fall.GegebenDerSuperadminInDenAnwendungenAsync();

        await seite.Anwendungen.EntferneInGebrauchAsync(new Anwendungszeile("kd", "kanbanD", null),
            "1 Aufgabe verwendet kanbanD in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.");
        await seite.Anwendungen.EntferneInGebrauchAsync(new Anwendungszeile("xs", feindlicherName, null),
            $"2 Aufgaben verwenden {feindlicherName} in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.");

        Assert.That(await seite.Anwendungen.SkriptLiefAsync(), Is.False);
    }

    [Test]
    public async Task B0542_O9_Wenn_ein_Verweis_100_Zeichen_ohne_Leerzeichen_hat_dann_bricht_er_bei_360_und_320_Pixeln_um()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:" + new string('W', 100));
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:" + Uri.EscapeDataString(string.Concat(Enumerable.Repeat("😀", 100))));
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");

        foreach (var breite in new[] { 360, 320 })
        {
            await seite.SetzeBreiteAsync(breite);
            await seite.Herkunft.ZeigtAsync("kd:" + new string('W', 100), "kd:" + string.Concat(Enumerable.Repeat("😀", 100)));
            Assert.That(await seite.Herkunft.ScrolltWaagerechtAsync(), Is.False, $"{breite} px");
        }
    }

    // Code-Review #108 B1 = UX M1, Abnahme-Probe wörtlich: Esc geht an den Abschnitt, in dem der Fokus liegt — auch wenn ein anderer
    // Abschnitt einen Entwurf hat; Kontrollpaar: Fokus im Beschreibungseditor verwirft nur die Beschreibung.
    [Test]
    public async Task B1_M1_Wenn_der_Fokus_im_Herkunftsformular_liegt_und_die_Beschreibung_einen_Entwurf_hat_dann_verwirft_Esc_nur_das_Herkunftsformular()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Entwurf-X");
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeAsync("R0");
        herkunft.VergissAnfragen();

        await herkunft.DrueckeAsync("Escape");

        await herkunft.FormularIstZuAsync();
        await herkunft.FokusAufHinzufuegenAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(await seite.Beschreibung.FeldwertAsync(), Is.EqualTo("Entwurf-X"), "Beschreibungsentwurf unverändert im Editor");

        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeAsync("R0");
        await seite.Beschreibung.HaengeAnAsync("!");
        await herkunft.DrueckeAsync("Escape");

        await seite.Beschreibung.ZeigtLeerzustandAsync(true);
        Assert.That(await herkunft.VerweisAsync(), Is.EqualTo("R0"), "Herkunftsformular bleibt");
        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(herkunft.SchreibendeAnfragen(), Is.Empty, "keine Schreibanfrage");
    }

    // B1, Varianten derselben Klasse: der Titelentwurf (Abschnitt „Felder“, Editor im Kopf des Fensters) gegen Herkunft und Beschreibung.
    [Test]
    public async Task B1_Wenn_ein_Titelentwurf_offen_ist_dann_verwirft_Esc_nur_den_Entwurf_des_Abschnitts_mit_dem_Fokus()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.Felder.WaehleDenTitelstiftAsync();
        await seite.Felder.SchreibeTitelAsync("Titel-Y");
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeAsync("R0");
        herkunft.VergissAnfragen();

        await herkunft.DrueckeAsync("Escape");

        await herkunft.FormularIstZuAsync();
        Assert.That(await seite.Felder.TitelfeldwertAsync(), Is.EqualTo("Titel-Y"), "Titelentwurf bleibt bei Fokus im Herkunftsformular");

        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Entwurf-X");
        await seite.Felder.SchreibeTitelAsync("Titel-Z");
        await seite.Felder.DrueckeAsync("Escape");

        await seite.Felder.TiteleditorIstZuAsync();
        Assert.That(await seite.Beschreibung.FeldwertAsync(), Is.EqualTo("Entwurf-X"), "Beschreibungsentwurf bleibt bei Fokus im Titel");

        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(herkunft.SchreibendeAnfragen(), Is.Empty);
    }

    // B1, Gegenrichtung der alten Variante Beschreibung↔Felder: Fokus im Beschreibungseditor verwirft nur die Beschreibung, der Titel bleibt.
    // Eigener Fall: Chromium bricht ein drittes `cancel` ohne neue Nutzeraktivierung nicht mehr ab (Esc am keydown kommt mit #100).
    [Test]
    public async Task B1_Wenn_der_Fokus_im_Beschreibungseditor_liegt_und_ein_Titelentwurf_offen_ist_dann_verwirft_Esc_nur_die_Beschreibung()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.Felder.WaehleDenTitelstiftAsync();
        await seite.Felder.SchreibeTitelAsync("Titel-Q");
        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Entwurf-X");

        await seite.Beschreibung.DrueckeAsync("Escape");

        await seite.Beschreibung.ZeigtLeerzustandAsync(true);
        Assert.That(await seite.Felder.TitelfeldwertAsync(), Is.EqualTo("Titel-Q"), "Titelentwurf bleibt bei Fokus in der Beschreibung");
        await seite.Aufgabenfenster.IstOffenAsync();
    }

    // B1, Grenze der Regel: liegt der Fokus in der Herkunft, die nichts zu verwerfen hat, geht Esc nicht still an die Beschreibung, sondern wird
    // zum Schließwunsch — dessen Rückfrage hält das Fenster auf, der Entwurf bleibt.
    [Test]
    public async Task B1_Wenn_der_Fokus_in_der_Herkunft_ohne_Entwurf_liegt_dann_fragt_Esc_nach_statt_den_Beschreibungsentwurf_zu_verwerfen()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Entwurf-X");
        await seite.Herkunft.FokussiereEntfernenAsync("kd:I0007");

        await seite.Herkunft.DrueckeAsync("Escape");

        await seite.Beschreibung.ZeigtRueckfrageAsync();
        Assert.That(await seite.Beschreibung.FeldwertAsync(), Is.EqualTo("Entwurf-X"));
        await seite.Aufgabenfenster.IstOffenAsync();
    }

    // B1, Variante „Rückfrage der Herkunft offen“: Esc wirkt wie „Weiter bearbeiten“.
    [Test]
    public async Task B1_Wenn_die_Rueckfrage_der_Herkunft_offen_ist_dann_wirkt_Esc_wie_Weiter_bearbeiten()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeAsync("R0");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await herkunft.ZeigtRueckfrageAsync();

        await herkunft.DrueckeAsync("Escape");

        await herkunft.KeineRueckfrageAsync();
        await herkunft.FokusAufVerweisAsync();
        Assert.That(await herkunft.VerweisAsync(), Is.EqualTo("R0"));
        await seite.Aufgabenfenster.IstOffenAsync();
    }

    // UX M2: Neuzeichnen nach fremder Änderung hält den Tastaturfokus am Knopf „Hinweis schließen“ (Inhaltsschlüssel, nie BODY).
    [Test]
    public async Task M2_Wenn_der_Fokus_auf_Hinweis_schliessen_liegt_und_eine_fremde_Aenderung_kommt_dann_bleiben_Hinweis_und_sichtbarer_Fokus()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:R00014");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await herkunft.ZeigtAsync("kd:I0007", "kd:R00014");
        await herkunft.EntferneMitTastaturAsync("kd:I0007");
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        Assert.That(await herkunft.ErreicheHinweisSchliessenMitTabAsync(), Is.True);

        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:9");

        await herkunft.ZeigtAsync("gw:9", "kd:R00014");
        await herkunft.HinweisAsync("Herkunft kd:I0007 entfernt.");
        await herkunft.FokusAufHinweisSchliessenAsync();

        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:10");

        await herkunft.ZeigtAsync("gw:10", "gw:9", "kd:R00014");
        await herkunft.FokusAufHinweisSchliessenAsync();
    }

    // UX M2, Variante: echte Herabstufung auf „eingeladen“, Entfernen per Enter — 403, Nachlesen, Lesefassung; der Fokus fällt nicht auf BODY.
    [Test]
    public async Task M2_Wenn_jb_nach_der_Herabstufung_per_Enter_entfernt_dann_Lesefassung_und_sichtbarer_Fokus_auf_der_Meldung()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenJbBearbeitetEntwicklungAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await using var seite = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.ZeigtAsync("kd:I0007");
        await fall.WennJbAufEntwicklungNurNochEingeladenIstAsync();

        await herkunft.EntferneMitTastaturAsync("kd:I0007");

        await herkunft.ZeigtKeineBedienelementeAsync();
        await herkunft.ZeigtAsync("kd:I0007");
        await herkunft.FokusAufMeldungAsync("Du darfst die Herkunft dieser Aufgabe nicht mehr ändern.");
        await seite.Aufgabenfenster.IstOffenAsync();
    }

    // UX M2, Klasse: auch das Hinzufügen nach der Herabstufung — das Formular fällt mit der Lesefassung weg, der Fokus nicht auf BODY.
    [Test]
    public async Task M2_Wenn_jb_nach_der_Herabstufung_per_Enter_hinzufuegt_dann_Lesefassung_und_sichtbarer_Fokus_auf_der_Meldung()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenJbBearbeitetEntwicklungAsync();
        await using var seite = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await fall.WennJbAufEntwicklungNurNochEingeladenIstAsync();

        await herkunft.TippeUndDrueckeEnterAsync("I0007");

        await herkunft.ZeigtKeineBedienelementeAsync();
        await herkunft.ZeigtLeerzustandAsync();
        await herkunft.FokusAufMeldungAsync("Du darfst die Herkunft dieser Aufgabe nicht mehr ändern.");
    }

    // UX M3: echter 404 beim Entfernen (Zugriff entzogen, Ereignis noch nicht angekommen) — das Fenster liest nach und zeigt seinen
    // Rahmenzustand ohne die alte Aufgabe und ohne Aktionen; der Fokus liegt im Rahmen.
    [Test]
    public async Task M3_Wenn_das_Entfernen_echt_404_antwortet_dann_liest_das_Fenster_nach_und_zeigt_den_Rahmenzustand_ohne_alte_Aufgabe()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await fall.GegebenJbBearbeitetEntwicklungAsync();
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await using var seite = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.SperreDenStromAsync();
        await seite.LadeNeuAsync();
        await herkunft.ZeigtAsync("kd:I0007");
        await fall.WennJbDenZugriffAufEntwicklungVerliertAsync();
        herkunft.VergissAnfragen();

        await herkunft.EntferneMitTastaturAsync("kd:I0007");

        await seite.Aufgabenfenster.ZeigtZustandAsync("Die Aufgabe ist nicht mehr verfügbar.");
        await seite.Aufgabenfenster.FokusLiegtImFensterAsync();
        await herkunft.IstNichtMehrImFensterAsync();
        var fenstertext = await seite.Aufgabenfenster.FenstertextAsync();
        Assert.That(fenstertext, Does.Not.Contain("kd:I0007").And.Not.Contain("Login reparieren"), "keine alte Aufgabe");
        Assert.That(herkunft.SchreibendeAnfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Login}/herkunft/kd%3AI0007" }));
    }

    // UX M4: fällt die einzige Anwendung vor dem Senden weg, steht nach dem Neuladen der Auswahl auch der Leerhinweis; der Verweis bleibt.
    [Test]
    public async Task M4_Wenn_die_einzige_Anwendung_vor_dem_Senden_entfernt_wird_dann_Feldmeldung_Leerhinweis_und_der_Verweis_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeAsync("I108");
        Assert.That((await fall.WennDieAnwendungEntferntWirdAsync(fall.Superadmin, "kd")).Status, Is.EqualTo(204));

        await herkunft.DrueckeAsync("Enter");

        await herkunft.AuswahlFehlerAsync("Diese Anwendung ist nicht mehr registriert. Wähle eine andere Anwendung.");
        await herkunft.ZeigtOhneAnwendungAsync();
        Assert.That(await herkunft.AuswahlAsync(), Is.EqualTo(new[] { "Anwendung wählen" }), "Auswahl neu geladen");
        Assert.That(await herkunft.VerweisAsync(), Is.EqualTo("I108"), "der Verweis bleibt");
    }

    // UX M5: per Touch ein sichtbarer Rückweg aus dem Herkunftsformular (Wortlaut „Verwerfen“ wie Beschreibung und Felder), ohne das Fenster.
    [TestCase(360, "Entwurf108")]
    [TestCase(320, "")]
    public async Task M5_Wenn_mi_per_Touch_Verwerfen_tippt_dann_ist_nur_der_Herkunftsentwurf_weg(int breite, string entwurf)
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        await using var seite = await fall.GegebenMiPerTouchImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
        var herkunft = seite.Herkunft;
        await seite.SetzeBreiteAsync(breite);
        await herkunft.WaehleHinzufuegenAsync();
        await herkunft.WaehleAnwendungAsync("kd");
        await herkunft.TippeAsync(entwurf);
        herkunft.VergissAnfragen();

        await herkunft.VerwerfenIstSichtbarAsync();
        await herkunft.TippeVerwerfenAsync();

        await herkunft.FormularIstZuAsync();
        await herkunft.KeineRueckfrageAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await herkunft.ZeigtLeerzustandAsync();
        Assert.That(herkunft.SchreibendeAnfragen(), Is.Empty);

        await herkunft.WaehleHinzufuegenAsync();
        Assert.That(await herkunft.VerweisAsync(), Is.Empty, "der verworfene Entwurf kommt nicht wieder");
    }

    // Unicode White_Space, Formatzeichen der Angriffsmatrix E3, Grenzen 100/101 in Codepunkten — dieselben Fälle wie die Unit-Tabelle.
    private static List<(string Verweis, bool Gueltig)> Regeltabelle()
    {
        int[] leerraum = [0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x20, 0x85, 0xA0, 0x1680, 0x2000, 0x200A, 0x2028, 0x2029, 0x202F, 0x205F, 0x3000];
        int[] format = [0xAD, 0x61C, 0x200B, 0x200E, 0x202A, 0x202E, 0x2060, 0x2066, 0x2069, 0xFEFF, 0xFFF9, 0xFFFB, 0xE0001, 0xE0020, 0xE007F];
        var tabelle = new List<(string, bool)>();
        foreach (var codepunkt in leerraum.Concat(format).Concat(Enumerable.Range(0, 0x20)).Concat(Enumerable.Range(0x7F, 0x21)))
        {
            var zeichen = char.ConvertFromUtf32(codepunkt);
            tabelle.Add((zeichen + "I0007", false));
            tabelle.Add(("I0" + zeichen + "007", false));
            tabelle.Add(("I0007" + zeichen, false));
        }

        var lachend = new StringBuilder();
        for (var nummer = 0; nummer < 100; nummer++)
        {
            lachend.Append("😀");
        }

        tabelle.Add((lachend.ToString(), true));
        tabelle.Add((lachend + "😀", false));
        tabelle.Add((new string('a', 100), true));
        tabelle.Add((new string('a', 101), false));
        tabelle.Add(("", false));
        tabelle.Add(("\ud83d", false));
        tabelle.Add(("a\ude00", false));
        tabelle.Add(("a:b", true));
        tabelle.Add(("￾", true));
        return tabelle;
    }

    private static async Task<AufgabeLesen> GegebenDieTestweltMitRegisterAsync()
    {
        var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        try
        {
            await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
            await fall.GegebenDieAnwendungAsync("gw", "gitreviewA");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }
}
