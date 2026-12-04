using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AufgabeAnlegenImBrowserTests
{
    private const string ZuErledigen = "Zu erledigen";
    private const string Fehlgeschlagen = "Die Aufgabe konnte nicht angelegt werden.";
    private const string EinzahlMeldung = "entw ist stillgelegt und kann nicht zuständig werden. Entferne das Kürzel oder wähle eine andere Person.";
    private const string MehrzahlMeldung = "entw, hk sind stillgelegt und können nicht zuständig werden. Entferne die Kürzel oder wähle andere Personen.";
    private const string Unbestaetigt = "Die Aufgabe konnte nicht bestätigt werden. Sie kann trotzdem angelegt worden sein.";

    // Derselbe Testfall gegen den Browser- und den API-Treiber (Leitplanke 10).
    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_mi_mit_1_und_2_auf_Entwicklung_Login_reparieren_anlegt_dann_liegt_3_mit_mi_oben_in_Zu_erledigen(bool imBrowser)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("Datenbank sichern", "Passwort zurücksetzen");

        var antwort = await fall.WennMiAnlegtAsync(imBrowser, "Login reparieren");

        if (antwort is not null)
        {
            AufgabeAnlegen.DannIstAngelegt(antwort, "entwicklung#3", "Login reparieren", ZuErledigen, "mi");
        }

        Assert.That(await fall.KartenAsync(ZuErledigen), Is.EqualTo(new[]
        {
            new Karteninhalt("#3", "Login reparieren", "mi"),
            new Karteninhalt("#2", "Passwort zurücksetzen", "mi"),
            new Karteninhalt("#1", "Datenbank sichern", "mi")
        }));
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        await PruefeDreiKartenAsync(seite);
        await seite.NeuLadenAsync();
        await PruefeDreiKartenAsync(seite);
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_im_Fenster_anlegt_dann_schliesst_es_und_die_Karte_liegt_oben_ohne_Neuladen()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("Datenbank sichern", "Passwort zurücksetzen");
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.NenntOrtAsync("Entwicklung · Zu erledigen");
        await dialog.ZustaendigeSindAsync("mi");
        await dialog.WennMiAnlegtAsync("Login reparieren");

        await PruefeDreiKartenAsync(seite);
        await seite.Boardsicht.ZeigtSpaltenAsync((ZuErledigen, "3"), ("In Arbeit", "0"), ("Erledigt", "0"));
    }

    [Test]
    public async Task Wenn_mi_mit_Umschalt_Strg_Enter_und_dann_mit_Strg_Enter_anlegt_dann_bleibt_das_Fenster_erst_offen_und_schliesst_dann()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("Datenbank sichern");
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var sicht = seite.Boardsicht;

        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");
        await dialog.LegeAnUndLasseOffenAsync();

        await dialog.PruefeOffenFuerNaechsteAsync("#2", "Login reparieren");
        await sicht.ZeigtAufgabenAsync(0, ("#2", "Login reparieren", "mi"), ("#1", "Datenbank sichern", "mi"));
        await dialog.ZustaendigeSindAsync("mi");
        await dialog.TippeTitelAsync("Logout reparieren");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();
        await sicht.ZeigtAufgabenAsync(0, ("#3", "Logout reparieren", "mi"), ("#2", "Login reparieren", "mi"), ("#1", "Datenbank sichern", "mi"));
        Assert.That((await fall.KartenAsync(ZuErledigen)).Select(karte => karte.Nummer), Is.EqualTo(new[] { "#3", "#2", "#1" }));
    }

    [Test]
    public async Task Wenn_mi_im_Titelfeld_von_Board_anlegen_n_tippt_dann_steht_n_im_Feld_und_kein_Fenster_oeffnet_sich()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await seite.Boardumschalter.OeffneAnlegenAsync("Pla");

        await seite.Boardumschalter.TitelIstFokussiertAsync();
        await dialog.DrueckeNAsync(seite.Boardumschalter.Titelfeld);

        await seite.Boardumschalter.TitelIstAsync("Plan");
        await dialog.IstZuAsync();
        await seite.Boardumschalter.BrichAbAsync(true);
        await dialog.OeffneMitNAsync();
    }

    [Test]
    public async Task Wenn_mi_Strg_Enter_gedrueckt_haelt_dann_entsteht_genau_eine_Aufgabe()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");

        await dialog.HalteStrgEnterAsync();

        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtSpaltenAsync((ZuErledigen, "1"), ("In Arbeit", "0"), ("Erledigt", "0"));
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(1));
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_mi_waehrend_einer_Antwort_von_2_s_ein_zweites_Mal_Strg_Enter_drueckt_dann_entsteht_genau_eine_Aufgabe()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await dialog.HalteAnlegenAnAsync(Aufgabenausgang.Angelegt, angekommen, freigabe);
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");

        await dialog.LegeAnAsync();
        await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await dialog.ZeigtSendenAsync("Login reparieren");
        await dialog.LegeAnAsync();
        await dialog.LegeAnUndLasseOffenAsync();
        await Task.Delay(2000);
        freigabe.SetResult();

        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", "mi"));
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(1));
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_michaela_mit_dem_Kuerzel_mi_anlegt_dann_ist_mi_vorbelegt_und_zustaendig()
    {
        await using var fall = await AufgabeAnlegen.GegebenMichaelaMitKuerzelMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.ZustaendigeSindAsync("mi");
        await dialog.WennMiAnlegtAsync("Login reparieren");

        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", "mi"));
        Assert.That(await fall.KartenAsync(ZuErledigen), Is.EqualTo(new[] { new Karteninhalt("#1", "Login reparieren", "mi") }));
    }

    [Test]
    public async Task Wenn_mi_ueber_Plus_in_In_Arbeit_und_ueber_Neue_Aufgabe_anlegt_dann_liegt_jede_oben_in_ihrer_Spalte()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneUeberPlusAsync("In Arbeit");
        await dialog.NenntOrtAsync("Entwicklung · In Arbeit");
        await dialog.WennMiAnlegtAsync("Login reparieren");
        await dialog.OeffneUeberKnopfAsync();
        await dialog.NenntOrtAsync("Entwicklung · Zu erledigen");
        await dialog.WennMiAnlegtAsync("Logout reparieren");
        await dialog.OeffneUeberPlusAsync("Erledigt");
        await dialog.WennMiAnlegtAsync("Datenbank sichern");

        await seite.Boardsicht.ZeigtSpaltenAsync((ZuErledigen, "1"), ("In Arbeit", "1"), ("Erledigt", "1"));
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "mi"));
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#2", "Logout reparieren", "mi"));
        await seite.Boardsicht.ZeigtAufgabenAsync(2, ("#3", "Datenbank sichern", "mi"));
    }

    [Test]
    public async Task Wenn_das_Anlegen_nach_2_s_mit_500_antwortet_dann_bleibt_das_Fenster_mit_dem_Titel_offen_und_Erneut_versuchen_legt_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await dialog.HalteAnlegenAnAsync(Aufgabenausgang.Serverfehler, angekommen, freigabe);
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");

        await dialog.LegeAnAsync();
        await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await dialog.ZeigtSendenAsync("Login reparieren");
        await Task.Delay(2000);
        freigabe.SetResult();

        await dialog.ZeigtFehlschlagAsync(Fehlgeschlagen, "Login reparieren");
        await dialog.FokusIstAsync("#aufgabe-erneut");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
        await dialog.HebeAbfangenAufAsync();
        await dialog.VersucheErneutAsync();
        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", "mi"));
    }

    [TestCase(Aufgabenausgang.Netzabbruch)]
    [TestCase(Aufgabenausgang.Fristablauf)]
    public async Task Wenn_die_Antwort_ausbleibt_dann_ist_der_Ausgang_unbestaetigt_und_der_Titel_bleibt(Aufgabenausgang ausgang)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");
        await dialog.HalteAnlegenAnAsync(ausgang, angekommen, freigabe);
        await LasseAusgehenAsync(dialog, ausgang, angekommen, freigabe);

        await dialog.ZeigtFehlschlagAsync(Unbestaetigt, "Login reparieren");
        await dialog.FokusIstAsync("#aufgabe-meldung");
        await dialog.HebeAbfangenAufAsync();
        await dialog.VersucheErneutAsync();
        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Login reparieren", "mi"));
    }

    [Test]
    public async Task Wenn_mi_ohne_Titel_Strg_Enter_drueckt_dann_bleibt_das_Fenster_offen_mit_dem_Hinweis_und_es_entsteht_keine_Karte()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.LegeAnAsync();

        await dialog.ZeigtTitelfehlerAsync("");
        await dialog.TippeTitelAsync("   ");
        await dialog.LegeAnMitMetaAsync();
        await dialog.ZeigtTitelfehlerAsync("   ");
        await seite.Boardsicht.ZeigtSpaltenAsync((ZuErledigen, "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Sitzung_abgelaufen_ist_dann_fuehrt_Strg_Enter_zur_Anmeldeseite()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.OeffneMitNAsync();
        await dialog.ZustaendigeSindAsync("mi");
        await dialog.TippeTitelAsync("Login reparieren");
        await fall.BeendeDieSitzungDesBrowsersAsync(seite);

        await dialog.LegeAnAsync();

        await dialog.AnmeldeseiteIstSichtbarAsync();
        await dialog.IstZuAsync();
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden"));
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
    }

    [Test]
    public async Task Wenn_entw_und_hk_stillgelegt_sind_dann_steht_am_Feld_Zustaendige_die_Meldung_in_Einzahl_und_Mehrzahl_und_Titel_und_Kuerzel_bleiben()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenEinStillgelegterAgentAsync("entw", "Entwickler");
        await fall.GegebenEinStillgelegterAgentAsync("hk", "Hanna Kurz");
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Testfall schreiben");

        await dialog.SetzeZustaendigeAsync("mi, entw");
        await dialog.LegeAnAsync();
        await dialog.ZeigtStillgelegteAsync(["entw"], EinzahlMeldung, "Testfall schreiben", "mi, entw");
        await dialog.SetzeZustaendigeAsync("mi, entw, hk");
        await dialog.LegeAnUndLasseOffenAsync();
        await dialog.ZeigtStillgelegteAsync(["entw", "hk"], MehrzahlMeldung, "Testfall schreiben", "mi, entw, hk");

        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero, "es entstand keine Aufgabe");
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(2));
        await fall.GegebenDerAgentIstZurueckgeholtAsync("entw");
        await fall.GegebenDerAgentIstZurueckgeholtAsync("hk");
        await dialog.SetzeZustaendigeAsync("mi, entw");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", "Testfall schreiben", "entw mi"));
    }

    [Test]
    public async Task W7_Wenn_entw_nach_dem_Oeffnen_des_Fensters_stillgelegt_wird_dann_weist_das_Anlegen_ab_und_Titel_und_Zustaendige_bleiben()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenEinStillgelegterAgentAsync("entw", "Entwickler");
        await fall.GegebenDerAgentIstZurueckgeholtAsync("entw");
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Testfall schreiben");
        await dialog.SetzeZustaendigeAsync("mi, entw");
        var still = await fall.Instanz.SendeAsync(ZustandApi.Setze("entw", ZustandApi.Stillgelegt, fall.Superadmin));
        Assert.That(still.Status, Is.EqualTo(200), "in einem zweiten Fenster wird entw stillgelegt");

        await dialog.LegeAnAsync();

        await dialog.ZeigtStillgelegteAsync(["entw"], EinzahlMeldung, "Testfall schreiben", "mi, entw");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Antwort_Kuerzel_mit_Markup_nennt_dann_stehen_sie_nur_als_Text_in_der_Meldung()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.AntworteAufAnlegenMitAsync(400, """{"fehler":"zustaendige.stillgelegt","kuerzel":["<img src=x onerror=window.__x=1>","k2",7,null,""]}""");
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");

        await dialog.LegeAnAsync();

        await dialog.ZeigtStillgelegteAsync(["<img src=x onerror=window.__x=1>", "k2"],
            "<img src=x onerror=window.__x=1>, k2 sind stillgelegt und können nicht zuständig werden. Entferne die Kürzel oder wähle andere Personen.",
            "Login reparieren", "mi");
        Assert.That(await dialog.MarkeGesetztAsync(), Is.False);
        Assert.That(await dialog.ElementeAusDerMeldungAsync(), Is.EqualTo(2), "nur die zwei bdi-Elemente, kein Element aus dem Text der Antwort");
        await dialog.HebeAbfangenAufAsync();
        await dialog.AntworteAufAnlegenMitAsync(400, """{"fehler":"zustaendige.stillgelegt"}""");
        await dialog.LegeAnAsync();
        await dialog.ZeigtZustaendigenfehlerAsync("Mindestens eine Person ist stillgelegt und kann nicht zuständig werden. Entferne ihr Kürzel oder wähle eine andere Person.", "mi");
    }

    private enum Sichtbar
    {
        Mi,
        Superadmin
    }

    public static IEnumerable<TestCaseData> AusgangMalSchliessversuchMalRolle() =>
        Variantenraster.Erzeuge(Enum.GetValues<Sichtbar>(), Aufgabenausgangsklasse.Fuer,
            (Sichtbar rolle, Schliessversuch versuch, Aufgabenausgang ausgang) =>
                new TestCaseData(ausgang, versuch, rolle == Sichtbar.Superadmin));

    [TestCaseSource(nameof(AusgangMalSchliessversuchMalRolle))]
    public async Task Wenn_das_Fenster_waehrend_der_Anfrage_verlassen_werden_soll_dann_bleibt_es_offen_bis_zum_Ausgang_und_zeigt_ihn(
        Aufgabenausgang ausgang, Schliessversuch versuch, bool superadmin)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        if (ausgang == Aufgabenausgang.ZustaendigeStillgelegt)
        {
            await fall.GegebenEinStillgelegterAgentAsync("entw", "Entwickler");
        }

        await using var seite = await OeffneAsync(fall, superadmin);
        var dialog = seite.Aufgabendialog;
        var kuerzel = "mi";
        if (superadmin)
        {
            kuerzel = "sa";
        }

        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await dialog.OeffneMitNAsync();
        await dialog.ZustaendigeSindAsync(kuerzel);
        var titel = TitelFuer(ausgang);
        await dialog.TippeTitelAsync(titel);
        await dialog.SetzeZustaendigeAsync(ZustaendigeFuer(ausgang, kuerzel));
        await dialog.HalteAnlegenAnAsync(ausgang, angekommen, freigabe);

        await LasseAusgehenAsync(dialog, ausgang, angekommen, freigabe, versuch);

        await PruefeAusgangAsync(fall, seite, ausgang, titel, kuerzel);
    }

    private static async Task LasseAusgehenAsync(Aufgabendialog dialog, Aufgabenausgang ausgang, TaskCompletionSource angekommen,
        TaskCompletionSource freigabe, Schliessversuch? versuch = null)
    {
        var mitFrist = ausgang == Aufgabenausgang.Fristablauf;
        if (mitFrist)
        {
            await dialog.StarteDieUhrAsync();
        }

        try
        {
            await dialog.LegeAnAsync();
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(5));
            if (versuch is Schliessversuch schliessversuch)
            {
                await dialog.VersucheZuSchliessenAsync(schliessversuch);
                Assert.That(await dialog.FokusLiegtNichtHinterDemFensterAsync(), Is.True, "der Fokus geht nie auf die Seite hinter dem Fenster");
            }

            if (mitFrist)
            {
                await dialog.LasseDieUhrLaufenAsync(14999);
                await dialog.IstGesperrtAsync();
                await dialog.LasseDieUhrLaufenAsync(1);
            }
            else
            {
                freigabe.TrySetResult();
            }
        }
        finally
        {
            freigabe.TrySetResult();
            if (mitFrist)
            {
                await dialog.TaueDieUhrAufAsync();
            }
        }
    }

    private static async Task PruefeAusgangAsync(AufgabeAnlegen fall, Anmeldeseite seite, Aufgabenausgang ausgang, string titel, string kuerzel)
    {
        var dialog = seite.Aufgabendialog;
        switch (ausgang)
        {
            case Aufgabenausgang.Angelegt:
                await dialog.IstZuAsync();
                await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", titel, kuerzel));
                Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.EqualTo(1));
                return;
            case Aufgabenausgang.TitelUngueltig:
                await dialog.ZeigtTitelfehlerAsync(titel);
                break;
            case Aufgabenausgang.ZustaendigeUnbekannt:
                await dialog.ZeigtZustaendigenfehlerAsync("Mindestens ein Kürzel ist unbekannt.", ZustaendigeFuer(ausgang, kuerzel));
                break;
            case Aufgabenausgang.ZustaendigeUngueltig:
                await dialog.ZeigtZustaendigenfehlerAsync("Höchstens 20 Kürzel.", ZustaendigeFuer(ausgang, kuerzel));
                break;
            case Aufgabenausgang.ZustaendigeStillgelegt:
                await dialog.ZeigtStillgelegteAsync(["entw"], EinzahlMeldung, titel, ZustaendigeFuer(ausgang, kuerzel));
                break;
            case Aufgabenausgang.Serverfehler:
                await dialog.ZeigtFehlschlagAsync(Fehlgeschlagen, titel);
                await dialog.FokusIstAsync("#aufgabe-erneut");
                break;
            case Aufgabenausgang.Netzabbruch or Aufgabenausgang.Fristablauf:
                await dialog.ZeigtFehlschlagAsync(Unbestaetigt, titel);
                await dialog.FokusIstAsync("#aufgabe-meldung");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Unbekannter Ausgang.");
        }

        Assert.That(await dialog.FokuszielIstAnklickbarAsync(), Is.True, "das Fokusziel nach dem Fehlausgang ist sichtbar und anklickbar");
        Assert.That(await fall.AnzahlImKopfAsync(ZuErledigen), Is.Zero);
        await dialog.SchliesseMitEscapeAsync();
        await dialog.OeffneMitNAsync();
        await dialog.ZustaendigeSindAsync(kuerzel);
        Assert.That(await dialog.FokuszielIstAnklickbarAsync(), Is.True, "das Fokusziel des wieder geöffneten Fensters ist sichtbar und anklickbar");
    }

    private static string TitelFuer(Aufgabenausgang ausgang)
    {
        if (ausgang == Aufgabenausgang.TitelUngueltig)
        {
            return new string('a', 201);
        }

        return "Login reparieren";
    }

    private static string ZustaendigeFuer(Aufgabenausgang ausgang, string kuerzel) => ausgang switch
    {
        Aufgabenausgang.ZustaendigeUnbekannt => kuerzel + ", xy",
        Aufgabenausgang.ZustaendigeUngueltig => string.Join(", ", Enumerable.Range(1, 21).Select(nummer => $"k{nummer}")),
        Aufgabenausgang.ZustaendigeStillgelegt => kuerzel + ", entw",
        _ => kuerzel
    };

    private static async Task<Anmeldeseite> OeffneAsync(AufgabeAnlegen fall, bool superadmin)
    {
        if (superadmin)
        {
            return await fall.GegebenDerSuperadminImBrowserAufEntwicklungAsync();
        }

        return await fall.GegebenMiImBrowserAufEntwicklungAsync();
    }

    private static async Task PruefeDreiKartenAsync(Anmeldeseite seite)
    {
        await seite.Boardsicht.ZeigtSpaltenAsync((ZuErledigen, "3"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await seite.Boardsicht.ZeigtAufgabenAsync(0,
            ("#3", "Login reparieren", "mi"), ("#2", "Passwort zurücksetzen", "mi"), ("#1", "Datenbank sichern", "mi"));
    }
}
