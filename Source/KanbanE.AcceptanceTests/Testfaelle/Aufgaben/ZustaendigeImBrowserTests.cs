using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00096 K4 und K5 im Browser gegen das echte Programm (B0945–B0948): Hot Path „Zuständige im Fenster setzen und entfernen, Karte darunter“ und
// Browser-Eigenes (Tastatur, Fokus, Ansage, Sendesperre, Fremdtext, zweite Sitzung); Zeilen der Angriffsmatrix I0106 O im Namen. K6 (Dialog „Neue Aufgabe“)
// sichern die bestehenden Tests von I0193 (ZustaendigeWaehlenImBrowserTests, erster Fall).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class ZustaendigeImBrowserTests
{
    private const string Markup = "<img src=x onerror=\"window.__x=1\">";
    private const string Mira = "mi Mira Imhof";
    private const string Entwickler = "entw Entwickler";
    private const string Clara = "ck Clara Kentner";

    [Test]
    public async Task K4_O1_O7_O8_Wenn_mi_unter_300_Personen_ent_tippt_und_Entwickler_uebernimmt_dann_genau_eine_Aenderung_Chip_und_Karte_ohne_Neuladen()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltMit300PersonenAsync();
        await fall.GegebenEinePersonMitNamenAsync("mk", Markup);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var zustaendige = seite.Aufgabenzustaendige;
        await seite.Aufgabenfenster.IstOffenAsync();
        await zustaendige.ZeigtAsync(Mira);
        await zustaendige.RegionenStehenImBaumAsync();

        await zustaendige.TippeAsync("ent");
        await zustaendige.ZeigtTrefferAsync("Entwickler · entw · Agent", "Clara Kentner · ck · Mensch");
        await zustaendige.SuchstatusIstAsync("2 Treffer.");
        Assert.That(await zustaendige.OptionenImDomAsync(), Is.EqualTo(2), "höchstens 20, nie 300; Vincent Lohr (stillgelegt) fehlt");
        await zustaendige.WaehleErstenMitEnterAsync();

        await zustaendige.ZeigtAsync(Entwickler, Mira);
        await zustaendige.ZeigtStatusAsync("„Entwickler“ ist zuständig.");
        await zustaendige.FokusLiegtImFeldAsync();
        await zustaendige.FeldWertIstAsync("");
        await zustaendige.ZeigtKeineListeAsync();
        Assert.That(zustaendige.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/zustaendige/entw" }), "genau eine Änderung");
        Assert.That(zustaendige.Suchanfragen(), Has.All.StartWith("GET /api/personen-suche"), "die Auswahl liest nur die Suche, nie die Liste aller Personen");
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "entw mi"));
        await seite.NeuLadenAsync();
        await zustaendige.ZeigtAsync(Entwickler, Mira);
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "entw mi"));

        await zustaendige.TippeAsync("mi");
        await zustaendige.ZeigtOptionMitZusatzAsync("Mira Imhof, mi, Mensch, schon zuständig", "schon zuständig");
        await zustaendige.DrueckeAsync("Escape");
        await zustaendige.ZeigtKeineListeAsync();
        await seite.Aufgabenfenster.IstOffenAsync();
        await zustaendige.TippeAsync("");

        await zustaendige.EntferneMitTastaturAsync("Entwickler");
        await zustaendige.ZeigtAsync(Mira);
        await zustaendige.ZeigtStatusAsync("„Entwickler“ ist nicht mehr zuständig.");
        await zustaendige.FokusLiegtAufEntfernenAsync("Mira Imhof");
        await zustaendige.FokusIstSichtbarAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "mi"));
        await zustaendige.EntferneMitTastaturAsync("Mira Imhof");
        await zustaendige.ZeigtNiemandZustaendigAsync();
        await zustaendige.FokusLiegtImFeldAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", ""));
        Assert.That(zustaendige.SchreibendeAnfragen(), Is.EqualTo(new[]
        {
            $"PUT /api/aufgaben/{fall.Login}/zustaendige/entw", $"DELETE /api/aufgaben/{fall.Login}/zustaendige/entw", $"DELETE /api/aufgaben/{fall.Login}/zustaendige/mi"
        }), "je Handlung genau eine Änderung, sonst keine schreibende Anfrage");

        await zustaendige.TippeAsync("img");
        await zustaendige.ZeigtTrefferAsync($"{Markup} · mk · Agent");
        Assert.That(await zustaendige.ElementeAsync("img"), Is.Zero, "der Name ist Text (O1)");
        await zustaendige.WaehleErstenMitEnterAsync();
        await zustaendige.ZeigtAsync($"mk {Markup}");
        await zustaendige.ZeigtStatusAsync($"„{Markup}“ ist zuständig.");
        Assert.That(await zustaendige.ElementeAsync("img, svg, b, i, a"), Is.Zero, "auch in Chip, Status und Entfernen (O1)");
        Assert.That(await zustaendige.SkriptLiefAsync(), Is.False);
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "mk"));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K4_O6_Wenn_jb_nur_lesen_darf_und_vl_stillgelegt_zustaendig_ist_dann_stehen_Chips_ohne_Auswahl_und_mi_entfernt_vl()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync(menschenMitBenutzer: true);
        await fall.GegebenZustaendigeSindAsync(fall.Login, "entw", "vl");
        await fall.WennDerSuperadminStilllegtAsync("vl");
        await using var jb = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");

        await jb.Aufgabenzustaendige.ZeigtAsync(Entwickler, Mira, "vl Vincent Lohr stillgelegt");
        await jb.Aufgabenzustaendige.ZeigtKeineAktionenAsync();

        await using var mi = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        await mi.Aufgabenzustaendige.ZeigtAsync(Entwickler, Mira, "vl Vincent Lohr stillgelegt");
        await mi.Aufgabenzustaendige.EntferneMitTastaturAsync("Vincent Lohr");
        await mi.Aufgabenzustaendige.ZeigtAsync(Entwickler, Mira);
        await mi.Aufgabenzustaendige.TippeAsync("vi");
        await mi.Aufgabenzustaendige.SuchstatusIstAsync("Keine Person gefunden. Versuche es mit einem anderen Kürzel oder Namen.");
        await mi.Aufgabenzustaendige.ZeigtKeineListeAsync();
    }

    [Test]
    public async Task K5_O4_Wenn_der_Server_2_s_braucht_dann_geht_je_Handlung_eine_Anfrage_Entfernen_ist_gesperrt_und_eine_spaete_Antwort_zeigt_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync(menschenMitBenutzer: true);
        await fall.GegebenZustaendigeSindAsync(fall.Login, "ck");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var zustaendige = seite.Aufgabenzustaendige;
        await zustaendige.ZeigtAsync(Clara, Mira);
        await zustaendige.VerzoegereDieWegeAsync(2000);

        await zustaendige.TippeAsync("entw");
        await zustaendige.ZeigtTrefferAsync("Entwickler · entw · Agent");
        await zustaendige.KlickeTrefferDoppeltAsync("Entwickler, entw, Agent");
        await zustaendige.ZeigtStatusAsync("Zuständige wird gesetzt …");
        await zustaendige.EntfernenIstGesperrtAsync("Mira Imhof", true);
        await zustaendige.FeldIstGesperrtAsync(true);
        await zustaendige.KlickeEntfernenTrotzSperreAsync("Mira Imhof");
        await zustaendige.ZeigtAsync(Clara, Mira);
        await zustaendige.ZeigtAsync(Clara, Entwickler, Mira);
        await zustaendige.EntfernenIstGesperrtAsync("Mira Imhof", false);
        await zustaendige.FeldIstGesperrtAsync(false);
        Assert.That(zustaendige.SchreibendeAnfragen(), Is.EqualTo(new[] { $"PUT /api/aufgaben/{fall.Login}/zustaendige/entw" }),
            "doppelter Klick und Entfernen während des Sendens: genau eine Anfrage");

        zustaendige.VergissAnfragen();
        await zustaendige.KlickeEntfernenAsync("Entwickler");
        await zustaendige.ZeigtStatusAsync("Zuständige wird entfernt …");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await seite.Aufgabenfenster.IstZuAsync();
        await zustaendige.IstNichtMehrImFensterAsync();
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "ck entw mi"));
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "ck mi"));
        Assert.That(zustaendige.SchreibendeAnfragen(), Is.EqualTo(new[] { $"DELETE /api/aufgaben/{fall.Login}/zustaendige/entw" }), "je Handlung genau eine Änderung");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K5_O5_Wenn_ck_inzwischen_stillgelegt_ist_oder_der_Server_scheitert_dann_liest_das_Fenster_nach_und_zeigt_den_gelesenen_Stand()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync(menschenMitBenutzer: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var zustaendige = seite.Aufgabenzustaendige;
        await zustaendige.ZeigtAsync(Mira);
        await zustaendige.TippeAsync("ck");
        await zustaendige.ZeigtTrefferAsync("Clara Kentner · ck · Mensch", "Entwickler · entw · Agent");
        await fall.WennDerSuperadminStilllegtAsync("ck");
        zustaendige.VergissAnfragen();

        await zustaendige.WaehleErstenMitEnterAsync();

        await zustaendige.ZeigtMeldungAsync("Clara Kentner ist stillgelegt und kann nicht zuständig werden.");
        await zustaendige.FeldIstUngueltigAsync();
        await zustaendige.ZeigtAsync(Mira);
        Assert.That(await zustaendige.WarteAufLesungenDerAufgabeAsync(fall.Login, 1), Is.EqualTo(1), "nach der Abweisung liest das Fenster nach");
        Assert.That(await fall.ZustaendigeKuerzelVonAsync(fall.Login), Is.EqualTo("mi"));

        await fall.GegebenEinePersonMitNamenAsync("xk", "Kollege Xaver");
        await zustaendige.TippeAsync("xk");
        await zustaendige.ZeigtTrefferAsync("Kollege Xaver · xk · Agent");
        await zustaendige.LasseDieWegeScheiternAsync(500);
        await zustaendige.WaehleErstenMitEnterAsync();
        await zustaendige.ZeigtMeldungAsync("Die Änderung der Zuständigen konnte nicht bestätigt werden.");
        await zustaendige.ZeigtAsync(Mira);

        await zustaendige.HebeDieUmleitungAsync();
        await zustaendige.LasseDieWegeNachDemSpeichernScheiternAsync(() => fall.WennDerSuperadminZustaendigMachtAsync(fall.Login, "xk"), 502);
        await zustaendige.TippeAsync("xk");
        await zustaendige.ZeigtTrefferAsync("Kollege Xaver · xk · Agent");
        await zustaendige.WaehleErstenMitEnterAsync();
        await zustaendige.ZeigtAsync(Mira, "xk Kollege Xaver");
        await zustaendige.ZeigtStatusAsync("„Kollege Xaver“ ist zuständig.");
        await zustaendige.ZeigtKeineMeldungAsync();
        Assert.That(await fall.ZustaendigeKuerzelVonAsync(fall.Login), Is.EqualTo("mi,xk"), "stimmt der gelesene Stand mit der Wahl, gilt sie als gespeichert");
    }

    [Test]
    public async Task K5_O3_Wenn_die_zweite_Sitzung_ck_zustaendig_macht_dann_zeigt_das_Fenster_ck_und_der_Beschreibungsentwurf_bleibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync(menschenMitBenutzer: true);
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var zustaendige = seite.Aufgabenzustaendige;
        var beschreibung = seite.Beschreibung;
        await beschreibung.ZeigtStandAsync(2);
        await beschreibung.WaehleDenStiftAsync();
        await beschreibung.HaengeAnAsync("\n\nMein Entwurf äöü");
        var entwurf = await beschreibung.FeldwertAsync();
        await zustaendige.TippeAsync("ent");
        await zustaendige.ZeigtTrefferAsync("Entwickler · entw · Agent", "Clara Kentner · ck · Mensch", "Vincent Lohr · vl · Mensch");

        await fall.WennDerSuperadminZustaendigMachtAsync(fall.Login, "ck");

        await zustaendige.ZeigtAsync(Clara, Mira);
        await zustaendige.ZeigtOptionMitZusatzAsync("Clara Kentner, ck, Mensch, schon zuständig", "schon zuständig");
        await zustaendige.ZeigtTrefferAsync("Entwickler · entw · Agent", "Clara Kentner · ck · Mensch schon zuständig", "Vincent Lohr · vl · Mensch");
        Assert.That(await beschreibung.FeldwertAsync(), Is.EqualTo(entwurf), "der Entwurf bleibt Zeichen für Zeichen");
        await zustaendige.FeldWertIstAsync("ent");

        await beschreibung.KlickeAsync("Speichern");
        await beschreibung.ZeigtStandAsync(4);
        Assert.That(await fall.ZustaendigeKuerzelVonAsync(fall.Login), Is.EqualTo("ck,mi"));
        await seite.Boardsicht.ZeigtAufgabenAsync(1, ("#1", "Login reparieren", "ck mi"));
    }

    [Test]
    public async Task O5_O9_Wenn_die_Suche_ausfaellt_oder_die_Aufgabe_20_Zustaendige_traegt_dann_stehen_die_Meldungen_am_Feld()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync(menschenMitBenutzer: true);
        await fall.GegebenDieAufgabeHatZustaendigeAsync(fall.Zweite, 20);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Zweite), "board");
        var zustaendige = seite.Aufgabenzustaendige;
        await seite.Aufgabenfenster.IstOffenAsync();
        await zustaendige.LasseDieSucheAusfallenAsync();

        await zustaendige.TippeAsync("entw");
        await zustaendige.SuchstatusIstAsync("Die Suche ist gerade nicht erreichbar. Versuche es erneut.");
        await zustaendige.ZeigtKeineListeAsync();
        await zustaendige.FeldWertIstAsync("entw");

        await zustaendige.HebeDieSucheUmleitungAsync();
        await zustaendige.TippeAsync("entw ");
        await zustaendige.TippeAsync("entw");
        await zustaendige.ZeigtTrefferAsync("Entwickler · entw · Agent");
        await zustaendige.WaehleErstenMitEnterAsync();
        await zustaendige.ZeigtMeldungAsync("Höchstens 20 Zuständige.");
        await zustaendige.FeldIstUngueltigAsync();
        Assert.That(await fall.ZustaendigeKuerzelVonAsync(fall.Zweite), Does.Not.Contain("entw"));
    }

    [Test]
    public async Task O5_Wenn_die_Antwort_der_aelteren_Suche_nach_der_neueren_kommt_dann_zeigt_die_Liste_nur_die_neuere()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync(menschenMitBenutzer: true);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var zustaendige = seite.Aufgabenzustaendige;
        await seite.Aufgabenfenster.IstOffenAsync();
        var gibFrei = await zustaendige.HalteDieSucheNachAsync("ent");

        await zustaendige.TippeUndWarteAufDieSucheAsync("ent");
        await zustaendige.TippeAsync("acht");
        await zustaendige.ZeigtTrefferAsync("Achtzeichen · acht8888 · Agent");
        gibFrei();
        await zustaendige.TippeAsync("acht ");
        await zustaendige.TippeAsync("acht");
        await zustaendige.ZeigtTrefferAsync("Achtzeichen · acht8888 · Agent");
        await zustaendige.SuchstatusIstAsync("1 Treffer.");
        Assert.That(await zustaendige.OptionstexteAsync(), Is.EqualTo(new[] { "Achtzeichen · acht8888 · Agent" }), "die späte Antwort zu „ent“ zeichnet nichts");
        Assert.That(zustaendige.SchreibendeAnfragen(), Is.Empty);
    }
}
