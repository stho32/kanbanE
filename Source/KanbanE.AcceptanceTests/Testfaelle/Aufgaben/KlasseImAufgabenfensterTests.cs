using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KlasseImAufgabenfensterTests
{
    [Test]
    public async Task K1_Wenn_Mi_die_Aufgabe_oeffnet_dann_bleibt_Fehler_in_jedem_Reiter_und_beim_Scrollen_im_Kopf()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, string.Join("\n\n", Enumerable.Repeat("Eine Zeile zum Scrollen.", 50)));
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.SetzeBreiteAsync(1120);

        await mi.Ansichten.IstGewaehltAsync("Inhalt");
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await mi.Aufgabenfenster.GenauEinSichtbarerDialogHeisstAsync("entwicklung#1 Klasse: Fehler Login reparieren");
        await mi.Aufgabenfenster.ScrolleDenInhaltAsync();
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Ansichten.WaehleAsync("Zeiten");
        await mi.Ansichten.IstGewaehltAsync("Zeiten");
        await mi.Aufgabenfenster.ZeigtKlasseVorDemTitelAsync("Fehler");
    }

    [Test]
    public async Task K1_Wenn_eine_Bezeichnung_wie_Markup_aussieht_dann_steht_sie_als_Text_im_Kopf()
    {
        const string bezeichnung = """<img src=x onerror="window.__x=1">""";
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync(bezeichnung);
        await using var mi = await fall.GegebenMiImBrowserAsync();
        var fenster = mi.Aufgabenfenster;
        fenster.BeobachteSkriptdialoge();

        await fall.WennDasFensterWechseltAsync(mi, fall.Login);
        await fenster.ZeigtBekannteKlasseAsync(bezeichnung);
        Assert.That(await fenster.MarkupImTitelAsync(), Is.Zero);
        Assert.That(fenster.Skriptdialoge, Is.Zero);
        Assert.That(await fenster.SkriptLiefAsync(), Is.False);
    }

    [Test]
    public async Task K2_Wenn_die_Aufgabe_keine_Klasse_traegt_dann_bleibt_der_Kopf_neutral()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Rechnung);

        await mi.Felder.ZeigtAsync("Zu erledigen", "Keine Klasse", [], "Keine Fälligkeit");
        await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();
    }

    [TestCase(0)]
    [TestCase(1500)]
    public async Task K3_Wenn_die_Vorgabe_die_Klasse_nicht_mehr_fuehrt_dann_steht_beim_naechsten_Oeffnen_ihr_Schluessel_im_Kopf(int leseverzoegerung)
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterMitSpaeterLeseantwortOeffnetAsync(fall.Login, leseverzoegerung);
        // Gegeben gilt erst, wenn der geöffnete Kopf „Fehler“ zeigt: vorher kann das erste Lesen noch ausstehen und läse die Vorgabe ohne die Klasse.
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await fall.GegebenDerSuperadminEntferntDieKlasseAsync("bug");

        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await fall.WennDasFensterWechseltAsync(mi, fall.Rechnung);
        await fall.WennDasFensterWechseltAsync(mi, fall.Login);
        await mi.Aufgabenfenster.ZeigtFremdeKlasseAsync("bug");
        await mi.Aufgabenfenster.GenauEinSichtbarerDialogHeisstAsync("entwicklung#1 Klasse: bug Login reparieren");

        await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("bug", "Fehler", "red");
        await fall.WennDasFensterWechseltAsync(mi, fall.Rechnung);
        await fall.WennDasFensterWechseltAsync(mi, fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
    }

    [Test]
    public async Task K4_Wenn_Jb_nur_liest_dann_sieht_er_dieselben_Kopffarben_und_keinen_Klassenknopf()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await using var jb = await fall.WennJbDasFensterOeffnetAsync(fall.Login);

        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await jb.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await jb.Aufgabenfenster.KlasseIstNurTextAsync();
        Assert.That(await jb.Aufgabenfenster.KopffarbenAsync(), Is.EqualTo(await mi.Aufgabenfenster.KopffarbenAsync()));
    }

    [Test]
    public async Task K5_Wenn_Mi_eine_Klasse_waehlt_dann_wechseln_Kopf_und_Felder_erst_mit_der_Antwort_gemeinsam()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Aufgabenfenster.BeobachteDenKlassenwechselAsync();
        var antwort = await mi.Aufgabenfenster.HalteDieNaechsteAntwortZurueckAsync("PATCH");

        // Der Server speichert und meldet die Änderung über den offenen Ereignisstrom; nur die Antwort auf die Wahl bleibt unterwegs.
        await mi.Aufgabenfenster.WarteAufDasLiveNachlesenAsync(() => mi.Felder.WaehleAsync("klasse", "Funktion"));
        await antwort.Gehalten;
        await mi.Felder.ZeigtStatusAsync("klasse", "Klasse wird gespeichert …");
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        Assert.That(await mi.Aufgabenfenster.KlassenchipsImKopfAsync(), Is.EqualTo(1));
        Assert.That(await mi.Aufgabenfenster.KlassenchipsInDenFeldernAsync(), Is.EqualTo(1));

        antwort.GibFrei();
        await mi.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Funktion");
        Assert.That(await mi.Aufgabenfenster.BeobachteteKlassenpaareAsync(), Is.EqualTo(new[] { "Fehler|Fehler", "Funktion|Funktion" }));

        await mi.Felder.HebeUmleitungenAufAsync();
        await mi.Felder.WaehleAsync("klasse", "Keine Klasse");
        await mi.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
        await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();
    }

    [Test]
    public async Task K6_Wenn_der_Superadmin_die_Klasse_wechselt_dann_folgt_Mis_Kopf_live_ohne_den_Titelentwurf_zu_verlieren()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await using var admin = await fall.GegebenDerSuperadminImFensterAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Felder.WaehleDenTitelstiftAsync();
        await mi.Felder.SchreibeTitelAsync("Login absichern");

        await admin.Felder.WaehleAsync("klasse", "Funktion");
        await admin.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Funktion");
        Assert.That(await mi.Felder.TitelfeldwertAsync(), Is.EqualTo("Login absichern"));
        await mi.Felder.FokusLiegtImTitelfeldAsync();

        await mi.LadeNeuAsync();
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Funktion");
    }

    [Test]
    public async Task K7_Wenn_Mi_die_Aufgabe_wechselt_dann_bleibt_von_der_Klasse_kein_Rest()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");

        await fall.WennDasFensterWechseltAsync(mi, fall.Rechnung);
        await mi.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();
        await fall.WennDasFensterWechseltAsync(mi, fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Felder.VerzoegereDasSpeichernAsync(2000);

        var antwort = mi.Felder.WarteAufDieAntwortDesSpeichernsAsync();
        await mi.Felder.WaehleAsync("klasse", "Funktion");
        await mi.Aufgabenfenster.KlickeSchliessenAsync();
        await mi.Aufgabenfenster.IstZuAsync();
        await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();
        await fall.WennDasFensterWechseltAsync(mi, fall.Rechnung);
        await antwort;
        await mi.WarteEinenZeichenschrittAsync();
        await mi.Aufgabenfenster.ZeigtKopfAsync("#2", "Rechnung prüfen");
        await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();
        await fall.WennDasFensterWechseltAsync(mi, fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Funktion");
    }

    [Test]
    public async Task B0821_Wenn_Mi_Herkunft_und_Signal_speichert_dann_bleibt_die_Klasse_im_Kopf()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Aufgabenfenster.BeobachteDenKlassenwechselAsync();

        await mi.Herkunft.WaehleHinzufuegenAsync();
        await mi.Herkunft.WaehleAnwendungAsync("kd");
        await mi.Herkunft.TippeUndDrueckeEnterAsync("I0007");
        await mi.Herkunft.ZeigtAsync("kd:I0007");
        await mi.Aufgabensignale.OeffneMenueMitTastaturAsync();
        await mi.Aufgabensignale.WaehleMitTastaturAsync("Ich habe Fragen");
        await mi.Aufgabensignale.ZeigtAsync("Ich habe Fragen");

        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        Assert.That(await mi.Aufgabenfenster.BeobachteteKlassenpaareAsync(), Is.EqualTo(new[] { "Fehler|Fehler" }));
    }

    [Test]
    public async Task B0821_Wenn_nach_einer_Vorgabeaenderung_der_Titel_speichert_dann_zeigen_Kopf_und_Felder_die_neue_Klassenvorgabe()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Aufgabenfenster.UnterbindeLiveNachlesenAsync();
        await fall.GegebenDerSuperadminEntferntDieKlasseAsync("bug");

        await mi.Felder.WaehleDenTitelstiftAsync();
        await mi.Felder.SchreibeTitelAsync("Login absichern");
        await mi.Felder.DrueckeAsync("Enter");
        await mi.Felder.ZeigtTitelstatusAsync("Titel gespeichert.");
        await mi.Aufgabenfenster.ZeigtFremdeKlasseAsync("bug");
        await mi.Felder.ZeigtAsync("In Arbeit", "bug", [], "Keine Fälligkeit");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task K8_Wenn_die_Palette_im_jeweiligen_Thema_erscheint_dann_haben_Kopftext_und_Fokusringe_Kontrast(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync(new Darstellung(IstTouch: false, IstDunkel: dunkel));
        await mi.Aufgabenfenster.SetzeBreiteAsync(1120);
        var farben = await mi.Aufgabenfenster.PalettenfarbenAsync();
        Assert.That(farben, Has.Length.EqualTo(16));

        foreach (var farbe in farben.Concat(["#000000", "#ffffff"]))
        {
            var aufgabe = await fall.GegebenEineAufgabeMitFarbeAsync(farbe);
            await fall.WennDasFensterWechseltAsync(mi, aufgabe);
            await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync(farbe);
            await mi.Aufgabenfenster.KontrasteGenuegenAsync(farbe);
        }
    }

    [TestCase(360)]
    [TestCase(320)]
    public async Task K8_Wenn_der_Kopf_schmal_ist_dann_hat_der_Titel_trotz_langer_Klasse_seine_Breite(int breite)
    {
        var bezeichnung = new string('W', 40);
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync(bezeichnung);
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.SetzeBreiteAsync(breite);

        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync(bezeichnung);
        await mi.Aufgabenfenster.KlasseStehtInEigenerZeileAsync();
        Assert.That(await mi.Felder.ScrolltDasFensterWaagerechtAsync(), Is.False);
        Assert.That(await mi.Aufgabenfenster.ScrolltWaagerechtAsync(), Is.False);
    }
}
