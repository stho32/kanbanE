using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// B1817 bis B1819 (R00170 K2, K5, K6, K7; Angriffsmatrix I0113 J2, J4, J6, L1, L4): die Zustände der Ansicht „Verlauf“ gegen das echte Programm — Ältere laden (Fokus, Statusregion,
// Fehler), Live nachlesen (Strommeldung, andere Aufgabe, keine Ansage) und Stil (360 px, hell und dunkel, 48 px). Die Eintragszeilen und Sätze prüfen VerlaufImBrowserTests und der Modultest.
// Bestand: „Login reparieren“ hat das Anlegen und je Bewegung einen Eintrag; so liegt die Zahl der Einträge genau fest (Anlegen + Bewegungen).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class VerlaufZustaendeImBrowserTests
{
    private const string Aelteres = "Ältere laden";
    private const string Nochmal = "Erneut versuchen";

    private static async Task<Treiber.Anmeldeseite> OeffneVerlaufAsync(AufgabeLesen fall)
    {
        var seite = await fall.GegebenMiImBrowserAsync();
        _ = seite.Verlauf;
        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await seite.Ansichten.WaehleAsync("Verlauf");
        return seite;
    }

    [Test]
    [CancelAfter(240_000)]
    public async Task B1817_Wenn_111_Eintraege_da_sind_dann_laedt_Aeltere_je_Seite_mit_Ansage_und_Fokus_und_nach_der_letzten_Seite_steht_der_Fokus_am_ersten_neuen_Eintrag()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAufgabeWurdeOftBewegtAsync(fall.Login, 110);
        await using var seite = await OeffneVerlaufAsync(fall);
        var verlauf = seite.Verlauf;

        await verlauf.ZeigtEintraegeAsync(50);
        await verlauf.ZeigtKnopfAsync(Aelteres);
        await verlauf.HalteDieNaechsteLesungAnAsync(nurMitCursor: true);
        await verlauf.DoppelklickeAsync(Aelteres);
        await verlauf.ZeigtAnsageAsync("Ältere Einträge laden …");
        verlauf.GibFrei();

        await verlauf.ZeigtEintraegeAsync(100);
        await verlauf.ZeigtAnsageAsync("50 ältere Einträge geladen.");
        Assert.That(verlauf.AnzahlLesungenMitCursor, Is.EqualTo(1), "der Doppelklick löst genau eine Lesung aus");
        await verlauf.FokusLiegtAufDemKnopfAsync(Aelteres);

        await verlauf.KlickeAsync(Aelteres);
        await verlauf.ZeigtEintraegeAsync(111);
        await verlauf.ZeigtAnsageAsync("11 ältere Einträge geladen.");
        await verlauf.ZeigtKeinenKnopfAsync(Aelteres);
        await verlauf.FokusLiegtAufEintragAsync(100);
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    [CancelAfter(240_000)]
    public async Task B1817_Wenn_das_Laden_der_Aelteren_scheitert_dann_steht_die_Meldung_mit_Erneut_versuchen_die_Eintraege_bleiben_und_der_zweite_Versuch_gelingt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAufgabeWurdeOftBewegtAsync(fall.Login, 55);
        await using var seite = await OeffneVerlaufAsync(fall);
        var verlauf = seite.Verlauf;
        await verlauf.ZeigtEintraegeAsync(50);
        await verlauf.HalteDieNaechsteLesungAnAsync(mitFehler: true, nurMitCursor: true);

        await verlauf.KlickeAsync(Aelteres);
        verlauf.GibFrei();

        await verlauf.ZeigtMeldungAsync("Ältere Einträge konnten nicht geladen werden.");
        await verlauf.ZeigtEintraegeAsync(50);
        await verlauf.FokusLiegtAufDemKnopfAsync(Nochmal);
        await verlauf.KlickeAsync(Nochmal);
        await verlauf.ZeigtEintraegeAsync(56);
        await verlauf.ZeigtAnsageAsync("6 ältere Einträge geladen.");
    }

    [Test]
    [CancelAfter(240_000)]
    public async Task B1818_Wenn_eine_Strommeldung_der_offenen_Aufgabe_kommt_dann_eine_stille_Lesung_der_ersten_Seite_und_die_Aelteren_entfallen_eine_andere_Aufgabe_liest_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAufgabeWurdeOftBewegtAsync(fall.Login, 55);
        await using var seite = await OeffneVerlaufAsync(fall);
        var verlauf = seite.Verlauf;
        await verlauf.ZeigtEintraegeAsync(50);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await verlauf.KlickeAsync(Aelteres);
        await verlauf.ZeigtEintraegeAsync(56);
        var vorher = verlauf.Lesungen.Count;

        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Rechnung, new { titel = "Rechnung anders" });
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { titel = "Login anders" });

        await verlauf.ZeigtEintraegeAsync(50);
        Assert.That((await verlauf.TexteAsync())[0], Does.Contain("„Login reparieren“ → „Login anders“"));
        await verlauf.ZeigtKnopfAsync(Aelteres);
        await verlauf.ZeigtAnsageAsync("");
        Assert.That(verlauf.Lesungen.Count, Is.EqualTo(vorher + 1), "genau eine Lesung für die Meldung der offenen Aufgabe, keine für die andere");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [TestCase(false)]
    [TestCase(true)]
    [CancelAfter(240_000)]
    public async Task B1819_Wenn_die_Ansicht_bei_360_px_steht_dann_kein_waagerechtes_Scrollen_Kontrast_mindestens_4_5_und_die_Knoepfe_48_px_hoch(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.WennMiDenTitelAendertUndZweimalBewegtAsync(fall.Login, new string('x', 190));
        await fall.GegebenDieAufgabeWurdeOftBewegtAsync(fall.Login, 55, neuesteNachgetragen: true);
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var verlauf = seite.Verlauf;
        await verlauf.StelleDieBreiteEinAsync(360);
        await verlauf.StelleDasFarbschemaEinAsync(dunkel);
        await seite.Aufgabenfenster.KlickeKarteAsync(new string('x', 190));
        await seite.Ansichten.WaehleAsync("Verlauf");

        await verlauf.ZeigtEintraegeAsync(50);
        Assert.That(await verlauf.WaagerechterUeberstandAsync(), Is.LessThanOrEqualTo(1), "kein waagerechtes Scrollen bei 360 px");
        Assert.That(await verlauf.KontrastAsync(".verlauf-satz"), Is.GreaterThanOrEqualTo(4.5), "Text");
        Assert.That(await verlauf.KontrastAsync(".verlauf-zeit"), Is.GreaterThanOrEqualTo(4.5), "Zeit");
        Assert.That(await verlauf.KontrastAsync(".verlauf-nachgetragen"), Is.GreaterThanOrEqualTo(4.5), "Marke „nachgetragen“");
        Assert.That(await verlauf.HoeheDesKnopfesAsync(Aelteres), Is.GreaterThanOrEqualTo(48));
    }
}
