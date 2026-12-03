using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00050 K4–K6 im Browser gegen das echte Programm (B0591–B0595): Hot Path „Signal setzen und zurücknehmen“ und Browser-Eigenes (Tastatur,
// Fokus, Ansage, Sendesperre, Fremdtext, Kontrast); Zeilen der Angriffsmatrix I0110 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed partial class SignaleImBrowserTests
{
    private const string Fragen = "Ich habe Fragen";
    private const string Wartet = "Wartet auf Systemressourcen";
    private const string Markup = "<img src=x onerror=\"window.__x=1\">";

    public enum Schliessweg
    {
        Escape,
        Tab,
        KlickDaneben,
        Einstieg
    }

    public enum Ausgangsklasse
    {
        Geoeffnet,
        NachAbweisung
    }

    [Test]
    public async Task K4_O1_O5_O6_Wenn_mi_Ich_habe_Fragen_waehlt_und_per_Tastatur_zuruecknimmt_dann_genau_ein_PUT_und_ein_DELETE_Text_in_Farbe_und_Fokus_am_Einstieg()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await seite.Aufgabenfenster.IstOffenAsync();
        await signale.ZeigtLeerzustandAsync();

        await signale.OeffneMenueMitTastaturAsync();
        Assert.That(await signale.AngeboteneAsync(), Is.EqualTo(new[] { Fragen, Wartet }), "nie „Fällig“");
        await signale.FokusAufOptionAsync(Fragen);
        await signale.WaehleMitTastaturAsync(Fragen);

        await signale.ZeigtAsync(Fragen);
        await signale.StatusAsync($"Signal „{Fragen}“ gesetzt.");
        await signale.FokusAufEinstiegAsync();
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/signale/fragen" }), "genau eine Änderung");
        Assert.That(await signale.ElementeAsync(".signale-eintrag .signal-farbig"), Is.EqualTo(1), "in der Farbe von violet");
        var kontraste = await signale.KontrasteAsync("#aufgabe-fenster section[data-abschnitt='signale']", "signal-farbig");
        Assert.That(kontraste["violet"], Is.GreaterThanOrEqualTo(4.5));
        await seite.LadeNeuAsync();
        await signale.ZeigtAsync(Fragen);

        signale.VergissAnfragen();
        await signale.NimmMitTastaturZurueckAsync(Fragen);
        await signale.ZeigtLeerzustandAsync();
        await signale.StatusAsync($"Signal „{Fragen}“ zurückgenommen.");
        await signale.FokusAufEinstiegAsync();
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Login}/signale/fragen" }));

        await fall.GegebenDasSignalAsync("markup", Markup, "red");
        await fall.GegebenDasSignalAsync("alt", "Alt", "rose");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "fragen");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "markup");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "alt");
        await fall.WennDerSuperadminDasSignalEntferntAsync("alt");
        await seite.LadeNeuAsync();
        await signale.ZeigtAsync(Fragen, Markup, "altnicht mehr eingerichtet");
        await signale.ZeigtEntferntesAsync("alt");
        Assert.That(await signale.ElementeAsync("img, svg, b, i, a"), Is.Zero, "die Bezeichnung ist Text (O1)");
        await signale.OeffneMenueMitTastaturAsync();
        Assert.That(await signale.AngeboteneAsync(), Is.EqualTo(new[] { Wartet }), "nur noch nicht getragene, nie ein entferntes");
        Assert.That(await signale.SkriptLiefAsync(), Is.False);

        await using var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await jb.Aufgabensignale.ZeigtAsync(Fragen, Markup, "altnicht mehr eingerichtet");
        Assert.That(await jb.Aufgabensignale.BedienelementeAsync(), Is.Zero, "nur lesen: kein Setzen, kein Zurücknehmen");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K4_US4_Wenn_mi_von_zwei_Signalen_das_erste_per_Tastatur_zuruecknimmt_dann_steht_der_Fokus_sichtbar_auf_dem_Zuruecknehmen_des_naechsten()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "fragen");
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "wartet");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.ZeigtAsync(Fragen, Wartet);
        await signale.EinstiegIstGesperrtAsync("Alle eingerichteten Signale sind gesetzt.");

        await signale.NimmMitTastaturZurueckAsync(Fragen);

        await signale.ZeigtAsync(Wartet);
        await signale.FokusAufZuruecknehmenAsync(Wartet);
        await signale.NimmMitTastaturZurueckAsync(Wartet);
        await signale.ZeigtLeerzustandAsync();
        await signale.FokusAufEinstiegAsync();
    }

    [Test]
    public async Task K4_Wenn_keine_Signale_eingerichtet_sind_dann_ist_der_Einstieg_fokussierbar_aber_nicht_ausloesbar()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.WennDerSuperadminDasSignalEntferntAsync("fragen");
        await fall.WennDerSuperadminDasSignalEntferntAsync("wartet");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");

        await seite.Aufgabensignale.ZeigtLeerzustandAsync();
        await seite.Aufgabensignale.EinstiegIstGesperrtAsync("Keine Signale eingerichtet.");
        Assert.That(seite.Aufgabensignale.SchreibendeAnfragen(), Is.Empty);
    }

    [Test]
    public async Task K5_O1_Wenn_mi_im_Fenster_ein_Signal_setzt_und_schliesst_dann_traegt_die_Karte_das_ruhende_Zeichen_ohne_Neuladen_des_Boards()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.KarteOhneZeichenAsync("Login reparieren");
        await seite.Aufgabenfenster.IstOffenAsync();

        await signale.OeffneMenueMitTastaturAsync();
        await signale.WaehleMitTastaturAsync(Fragen);
        await signale.ZeigtAsync(Fragen);
        await seite.Aufgabenfenster.KlickeSchliessenAsync();

        await signale.KarteTraegtAsync("Login reparieren", $"Signal: {Fragen}", Fragen, farbig: true);
        Assert.That(await signale.KontrastDesZeichensAsync("Login reparieren"), Is.GreaterThanOrEqualTo(4.5), "Mischton aus Palettenlinie und Textfarbe");
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/signale/fragen" }), "ohne Neuladen, ohne zweite Änderung");
        await signale.KarteOhneZeichenAsync("Rechnung prüfen");

        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "wartet");
        await fall.GegebenDasSignalAsync("alt", "Alt", "rose");
        await fall.GegebenDasGetrageneSignalAsync(fall.Rechnung, "alt");
        await fall.WennDerSuperadminDasSignalEntferntAsync("alt");
        await seite.LadeNeuAsync();
        await signale.KarteTraegtAsync("Login reparieren", $"Signale: {Fragen}, {Wartet}", $"{Fragen}, {Wartet}", farbig: true);
        await signale.KarteTraegtAsync("Rechnung prüfen", "Signal: alt", "alt", farbig: false);
    }

    [Test]
    public async Task K5_O1_O8_Wenn_Bezeichnungen_Markup_oder_Ueberlaenge_haben_dann_Text_hoechstens_zwei_Zeilen_und_der_zugaengliche_Name_vollstaendig()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasSignalAsync("fett", "<b>x</b>", "red");
        await fall.GegebenDasGetrageneSignalAsync(fall.Rechnung, "fett");
        var lang = new[] { new string('A', 49) + "1", new string('B', 49) + "2", new string('C', 49) + "3" };
        for (var nummer = 0; nummer < lang.Length; nummer++)
        {
            await fall.GegebenDasSignalAsync($"lang{nummer}", lang[nummer], "blue");
            await fall.GegebenDasGetrageneSignalAsync(fall.Login, $"lang{nummer}");
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Brett, "board");
        var signale = seite.Aufgabensignale;

        await signale.KarteTraegtAsync("Rechnung prüfen", "Signal: <b>x</b>", "<b>x</b>", farbig: true);
        Assert.That(await signale.ElementeImZeichenAsync("Rechnung prüfen", "b"), Is.Zero, "Text, kein Markup");
        await signale.KarteTraegtAsync("Login reparieren", "Signale: " + string.Join(", ", lang), string.Join(", ", lang), farbig: true);
        var zeilen = await signale.NamenzeilenUndAbgeschnittenAsync("Login reparieren");
        Assert.That(zeilen[0], Is.LessThanOrEqualTo(2.05), "höchstens zwei Zeilen");
        Assert.That(zeilen[1], Is.EqualTo(1), "abgeschnitten mit …");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task K5_B0591_Wenn_alle_16_Palettenfarben_im_Abschnitt_und_auf_der_Karte_abgetastet_werden_dann_Text_4_5_zu_1_und_kein_waagerechtes_Scrollen(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "fragen");
        Anmeldeseite? geoeffnet;
        if (dunkel)
        {
            geoeffnet = await fall.GegebenMiImDunklenBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
        }
        else
        {
            geoeffnet = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        }

        await using var seite = geoeffnet;
        var signale = seite.Aufgabensignale;
        await signale.ZeigtAsync(Fragen);

        var imAbschnitt = await signale.KontrasteAsync("#aufgabe-fenster section[data-abschnitt='signale']", "signal-farbig");
        var aufDerKarte = await signale.KontrasteAsync("li.ka", "signal-zeichen signal-farbig");

        Assert.That(imAbschnitt.Keys, Has.Count.EqualTo(16));
        Assert.That(imAbschnitt.Where(paar => paar.Value < 4.5).Select(paar => $"{paar.Key}: {paar.Value:0.00}"), Is.Empty, "Text im Abschnitt 4,5:1");
        Assert.That(aufDerKarte.Where(paar => paar.Value < 3.0).Select(paar => $"{paar.Key}: {paar.Value:0.00}"), Is.Empty, "Zeichen 3:1 gegen die Kartenfläche");
        foreach (var breite in new[] { 360, 320 })
        {
            await seite.SetzeBreiteAsync(breite);
            await signale.ZeigtAsync(Fragen);
            Assert.That(await signale.ScrolltWaagerechtAsync(), Is.False, $"{breite} px");
        }
    }

    [Test]
    public async Task K6_O5_Wenn_der_Server_2_Sekunden_braucht_dann_je_Handlung_genau_eine_Aenderung_gesperrtes_Zuruecknehmen_und_keine_spaete_Antwort_nach_dem_Schliessen()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await fall.GegebenDasGetrageneSignalAsync(fall.Login, "wartet");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.ZeigtAsync(Wartet);
        await signale.VerzoegereAsync(2000);

        await signale.OeffneMenueMitTastaturAsync();
        await signale.WaehleMitTastaturAsync(Fragen);
        await signale.DrueckeAsync("Enter");
        await signale.StatusAsync("Signal wird gesetzt …");
        Assert.That(await signale.ZuruecknehmenIstGesperrtAsync(Wartet), Is.True, "Zurücknehmen während des Sendens gesperrt");
        await signale.KlickeZuruecknehmenAsync(Wartet);
        await signale.WarteAufAntwortAsync("PUT");
        await signale.ZeigtAsync(Fragen, Wartet);
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/signale/fragen" }), "zweimal Enter, ein PUT");

        signale.VergissAnfragen();
        await signale.KlickeZuruecknehmenAsync(Fragen);
        await signale.KlickeZuruecknehmenAsync(Fragen);
        await signale.StatusAsync("Signal wird zurückgenommen …");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await signale.WarteAufAntwortAsync("DELETE");
        await seite.WarteEinenZeichenschrittAsync();
        Assert.That(await signale.ElementeAsync("*"), Is.Zero, "die späte Antwort zeichnet nichts in ein geschlossenes Fenster");
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Login}/signale/fragen" }), "Doppelklick, ein DELETE");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K6_O6_Wenn_der_Superadmin_das_angebotene_Signal_inzwischen_entfernt_hat_dann_Meldung_mit_Zuordnung_und_es_wird_nicht_mehr_angeboten()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.OeffneMenueMitTastaturAsync();
        Assert.That(await signale.AngeboteneAsync(), Is.EqualTo(new[] { Fragen, Wartet }));

        await fall.WennDerSuperadminDasSignalEntferntAsync("fragen");
        await signale.WaehleMitTastaturAsync(Fragen);

        await signale.MeldungAsync("Dieses Signal ist nicht mehr eingerichtet.");
        await signale.ZeigtLeerzustandAsync();
        await signale.OeffneMenueMitTastaturAsync();
        Assert.That(await signale.AngeboteneAsync(), Is.EqualTo(new[] { Wartet }), "fragen wird danach nicht mehr angeboten");
    }

    [TestCase(500, false, false, "Die Signaländerung konnte nicht bestätigt werden.")]
    [TestCase(0, false, false, "Die Signaländerung konnte nicht bestätigt werden.")]
    [TestCase(500, false, true, "Die Signaländerung konnte nicht bestätigt werden. Sie kann trotzdem gespeichert worden sein.")]
    [TestCase(500, true, false, "")]
    public async Task K6_Wenn_das_Setzen_scheitert_dann_liest_das_Fenster_nach_und_meldet_nur_was_abweicht(int status, bool serverHatGespeichert,
        bool nachlesenScheitert, string meldung)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await signale.ZeigtLeerzustandAsync();
        Func<Task>? vorDerAntwort = null;
        if (serverHatGespeichert)
        {
            vorDerAntwort = () => fall.GegebenDasGetrageneSignalAsync(fall.Login, "fragen");
        }

        await signale.BeantworteAsync("PUT", status, vorDerAntwort);
        if (nachlesenScheitert)
        {
            await signale.LassNachlesenScheiternAsync(fall.Login);
        }

        await signale.OeffneMenueMitTastaturAsync();
        await signale.WaehleMitTastaturAsync(Fragen);

        if (meldung == "")
        {
            await signale.ZeigtAsync(Fragen);
            await signale.StatusAsync($"Signal „{Fragen}“ gesetzt.");
            await signale.KeineMeldungAsync();
            return;
        }

        await signale.MeldungAsync(meldung);
        if (!nachlesenScheitert)
        {
            await signale.ZeigtLeerzustandAsync();
        }
    }

    [Test]
    public async Task K6_B0593_Wenn_der_Superadmin_in_einer_zweiten_Sitzung_wartet_setzt_dann_zeigt_das_Fenster_beide_der_Entwurf_bleibt_und_speichert_ohne_Konflikt()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await signale.OeffneMenueMitTastaturAsync();
        await signale.WaehleMitTastaturAsync(Fragen);
        await signale.ZeigtAsync(Fragen);
        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Entwurf ✓ bleibt");

        await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, "wartet");

        await signale.ZeigtAsync(Fragen, Wartet);
        Assert.That(await seite.Beschreibung.FeldwertAsync(), Is.EqualTo("Entwurf ✓ bleibt"), "der offene Entwurf bleibt Zeichen für Zeichen");
        await signale.KeineMeldungAsync();

        await seite.LadeNeuAsync();
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await fall.WennSignalZurueckgenommenWirdAsync(fall.Superadmin, fall.Login, "wartet");
        await signale.ZeigtAsync(Fragen);
        signale.VergissAnfragen();
        await seite.Beschreibung.WaehleDenStiftAsync();
        await seite.Beschreibung.FuegeEinAsync("Folgende Änderung");
        await seite.Beschreibung.DrueckeAsync("Control+Enter");
        await seite.Beschreibung.WarteAufDieAntwortDesSpeichernsAsync();
        Assert.That(signale.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PATCH /api/aufgaben/{fall.Login}" }), "gespeichert ohne 409 und ohne Wiederholung");
        Assert.That(await fall.BestandVonAsync(fall.Login), Does.StartWith("5|Folgende Änderung"));
    }

    [Test]
    public async Task B0593_Wenn_das_Menue_offen_ist_und_ein_anderer_ein_Signal_setzt_dann_bleibt_es_offen_und_bietet_es_nicht_mehr_an()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await signale.OeffneMenueMitTastaturAsync();
        Assert.That(await signale.AngeboteneAsync(), Is.EqualTo(new[] { Fragen, Wartet }));

        await fall.WennDerSuperadminDasSignalSetztAsync(fall.Login, "wartet");

        await signale.ZeigtAsync(Wartet);
        await signale.MenueIstOffenAsync();
        Assert.That(await signale.AngeboteneAsync(), Is.EqualTo(new[] { Fragen }));
        Assert.That(signale.SchreibendeAnfragen(), Is.Empty);
    }

    [Test]
    public async Task B0592_Wenn_Enter_vor_dem_Laden_des_Angebots_kommt_dann_oeffnet_das_Menue_danach_mit_dem_Fokus_auf_der_ersten_Wahl()
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Brett, "board");
        var signale = seite.Aufgabensignale;
        await signale.VerzoegereDasAngebotAsync(1500);
        await seite.OeffneHashAsync(AufgabeLesen.Fensteradresse(fall.Login)[1..]);
        await seite.Aufgabenfenster.IstOffenAsync();

        await signale.DrueckeEnterAmEinstiegAsync();

        await signale.MenueIstOffenAsync();
        await signale.FokusAufOptionAsync(Fragen);
        Assert.That(signale.SchreibendeAnfragen(), Is.Empty);
    }

    private static IEnumerable<TestCaseData> Schliessfaelle() =>
        from weg in Enum.GetValues<Schliessweg>()
        from ausgang in Enum.GetValues<Ausgangsklasse>()
        select new TestCaseData(weg, ausgang).SetName($"B0592_Menue_schliesst_ueber_{weg}_nach_{ausgang}_ohne_zu_senden");

    [TestCaseSource(nameof(Schliessfaelle))]
    public async Task B0592_Wenn_das_Menue_ueber_einen_Schliessweg_zugeht_dann_ist_nichts_gesendet_das_Fenster_offen_und_der_Einstieg_bedienbar(Schliessweg weg,
        Ausgangsklasse ausgang)
    {
        await using var fall = await AufgabeLesen.GegebenDieSignalweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var signale = seite.Aufgabensignale;
        if (ausgang == Ausgangsklasse.NachAbweisung)
        {
            await signale.OeffneMenueMitTastaturAsync();
            await fall.WennDerSuperadminDasSignalEntferntAsync("fragen");
            await signale.WaehleMitTastaturAsync(Fragen);
            await signale.MeldungAsync("Dieses Signal ist nicht mehr eingerichtet.");
        }

        await signale.OeffneMenueMitTastaturAsync();
        await signale.MenueIstOffenAsync();
        signale.VergissAnfragen();

        switch (weg)
        {
            case Schliessweg.Escape:
                await signale.DrueckeAsync("Escape");
                break;
            case Schliessweg.Tab:
                await signale.DrueckeAsync("Tab");
                break;
            case Schliessweg.KlickDaneben:
                await signale.KlickeDanebenAsync();
                break;
            case Schliessweg.Einstieg:
                await signale.KlickeEinstiegAsync();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(weg), weg, "Unbekannter Schließweg.");
        }

        await signale.MenueIstZuAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(signale.SchreibendeAnfragen(), Is.Empty, "Schließen sendet nichts");
        await signale.OeffneMenueMitTastaturAsync();
        await signale.MenueIstOffenAsync();
    }
}
