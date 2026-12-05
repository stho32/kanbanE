using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class ZustaendigeWaehlenImBrowserTests
{
    [Test]
    public async Task Wenn_mi_unter_300_Personen_nach_ent_sucht_und_mit_Enter_waehlt_dann_legt_erst_Strg_Enter_mit_beiden_an()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMit300PersonenAsync();
        await fall.GegebenAnlegeanfragenWerdenGezaehltAsync();
        await fall.WennMiHinterIhrKuerzelTipptAsync(", ent");
        await fall.DannErscheinenDieDreiTrefferAsync();
        await fall.DannIstNochKeinTrefferAktivAsync();

        await fall.WennMiDenErstenTrefferMitEnterWaehltAsync();

        await fall.DannIstDieAuswahlGeschlossenAsync("mi, entw, ");
        await fall.DannIstNochKeineAufgabeAngelegtAsync();
        fall.DannWurdeNochNichtGesendet();
        await fall.WennMiAnlegtAsync();
        await fall.DannTraegtDieKarteAsync("entw mi");
        fall.DannWurdeGenauEinmalGesendet();
    }

    [Test]
    public async Task Wenn_mi_Esc_drueckt_dann_schliesst_erst_die_Auswahl_und_dann_der_Dialog()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ent");
        await fall.DannErscheinenDieDreiTrefferAsync();

        await fall.WennMiEscapeDruecktAsync();
        await fall.DannIstDieAuswahlGeschlossenAsync("mi, ent");
        await fall.WennMiEscapeDruecktAsync();

        await fall.DannIstDerDialogGeschlossenAsync();
        await fall.DannIstNochKeineAufgabeAngelegtAsync();
    }

    [TestCase(null)]
    [TestCase("Shift")]
    [TestCase("Control")]
    public async Task Wenn_mi_nach_der_Wahl_Enter_gedrueckt_haelt_dann_bleibt_der_Dialog_offen_und_erst_Strg_Enter_sendet(string? zwischentaste)
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenAnlegeanfragenWerdenGezaehltAsync();
        await fall.WennMiHinterIhrKuerzelTipptAsync(", ent");
        await fall.DannErscheinenDieDreiTrefferAsync();

        await fall.WennMiDenErstenTrefferAktiviertUndEnterHaeltAsync(4, zwischentaste);

        await fall.DannIstDieAuswahlGeschlossenAsync("mi, entw, ");
        fall.DannWurdeNochNichtGesendet();
        await fall.WennMiAnlegtAsync();
        await fall.DannTraegtDieKarteAsync("entw mi");
        fall.DannWurdeGenauEinmalGesendet();
    }

    [TestCase(null)]
    [TestCase("Shift")]
    [TestCase("Control")]
    public async Task Wenn_mi_Esc_gedrueckt_haelt_dann_schliesst_nur_die_Auswahl_und_erst_ein_neuer_Druck_den_Dialog(string? zwischentaste)
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ent");
        await fall.DannErscheinenDieDreiTrefferAsync();

        await fall.WennMiEscapeHaeltAsync(4, zwischentaste);

        await fall.DannIstDieAuswahlGeschlossenAsync("mi, ent");
        await fall.WennMiEscapeDruecktAsync();
        await fall.DannIstDerDialogGeschlossenAsync();
    }

    [Test]
    public async Task Wenn_mi_nach_drei_gleichnamigen_Personen_sucht_dann_nennen_Anzeige_und_Optionsname_abgebildet_Mensch_und_Agent()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitDreiGleichnamigenAsync();

        await fall.WennMiDasSuchstueckAnhaengtAsync("Alex");

        await fall.DannNennenAnzeigeUndOptionsnameDieArtenAsync();
    }

    [Test]
    public async Task Wenn_die_Suchantwort_kein_mitBenutzer_nennt_dann_bleibt_es_bei_Mensch()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitDreiGleichnamigenAsync();
        await fall.GegebenDieSucheLiefertKeinMitBenutzerAsync();

        await fall.WennMiDasSuchstueckAnhaengtAsync("Alex");

        await fall.DannNenntDieAuswahlEinenMenschenAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_bei_laufender_Suche_ohne_Aenderung_des_Feldes_sendet_dann_erscheint_die_Antwort_nicht_und_es_wird_einmal_gesendet(bool sendet)
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenDasAnlegenWartetAufFreigabeAsync();
        await fall.GegebenDieSucheNachCkWirdAufgehaltenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ck");
        await fall.DannIstDieSucheNachCkUnterwegsAsync();

        if (!sendet)
        {
            await fall.WennDieAntwortZuCkAnkommtAsync();
            await fall.DannErscheinenDieZweiTrefferZuCkAsync();
            return;
        }

        await fall.WennMiAnlegtUndOffenLaesstAsync();
        await fall.DannIstDieAuswahlBeimSendenSchonGeschlossenAsync();
        await fall.WennDieAntwortZuCkAnkommtAsync();
        await fall.DannBleibtDieAuswahlLeerAsync();
        await fall.WennDasAnlegenWeiterlaeuftAsync();
        await fall.DannTraegtDieKarteAsync("ck mi");
        fall.DannWurdeGenauEinmalGesendet();
    }

    [TestCase("ent", "Clara Kentner, ck, Mensch", "mi, ck, ")]
    [TestCase("JB", "Jonas Bauer, jb, Mensch", "mi, jb, ")]
    public async Task Wenn_mi_einen_Treffer_anklickt_dann_wird_das_Kuerzel_uebernommen(string suchstueck, string person, string feldtext)
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync(suchstueck);

        await fall.WennMiDenTrefferAnklicktAsync(person);

        await fall.DannIstDieAuswahlGeschlossenAsync(feldtext);
        await fall.DannIstNochKeineAufgabeAngelegtAsync();
    }

    [Test]
    public async Task Wenn_mi_bei_offener_Auswahl_Tab_drueckt_dann_bleibt_das_getippte_Kuerzel_stehen()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ck");
        await fall.DannWirdAngesagtAsync("2 Treffer.");

        await fall.WennMiTabDruecktAsync();

        await fall.DannIstDieAuswahlGeschlossenAsync("mi, ck", fokusImFeld: false);
    }

    [Test]
    public async Task Wenn_mi_ein_bekanntes_Kuerzel_tippt_und_ohne_Wahl_anlegt_dann_traegt_die_Karte_es()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ck");
        await fall.DannWirdAngesagtAsync("2 Treffer.");

        await fall.WennMiAnlegtAsync();

        await fall.DannIstDerDialogGeschlossenAsync();
        await fall.DannTraegtDieKarteAsync("ck mi");
    }

    [Test]
    public async Task Wenn_mi_bei_offener_Auswahl_anlegt_und_offen_laesst_dann_ist_sie_schon_beim_Senden_zurueckgesetzt()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenDasAnlegenWartetAufFreigabeAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ck");
        await fall.DannWirdAngesagtAsync("2 Treffer.");

        await fall.WennMiAnlegtUndOffenLaesstAsync();
        await fall.DannIstDieAuswahlBeimSendenSchonGeschlossenAsync();
        await fall.WennDasAnlegenWeiterlaeuftAsync();

        await fall.DannBleibtDieAuswahlZurueckgesetztAsync(anlegen: true);
        await fall.DannTraegtDieKarteAsync("ck mi");
    }

    [Test]
    public async Task Wenn_Enter_ohne_aktiven_Treffer_gedrueckt_wird_dann_legt_mi_wie_bisher_an()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ck");
        await fall.DannWirdAngesagtAsync("2 Treffer.");

        await fall.WennMiEnterDruecktAsync();

        await fall.DannIstDerDialogGeschlossenAsync();
        await fall.DannTraegtDieKarteAsync("ck mi");
    }

    [Test]
    public async Task Wenn_mi_ein_unbekanntes_Kuerzel_trotz_aehnlichem_Treffer_sendet_dann_bleibt_der_Feldfehler()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("xy");
        await fall.DannWirdAngesagtAsync("1 Treffer.");

        await fall.WennMiAnlegtAsync();

        await fall.DannIstDieAuswahlGeschlossenAsync("mi, xy");
        await fall.DannIstDasKuerzelUnbekanntAsync("mi, xy");
        await fall.DannIstNochKeineAufgabeAngelegtAsync();
    }

    [Test]
    public async Task Wenn_eine_Person_stillgelegt_ist_dann_fehlt_sie_in_der_Auswahl_und_getippt_wird_sie_abgewiesen()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitStillgelegtemAgentenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("alt");
        await fall.DannWirdAngesagtAsync("Keine Person gefunden. Versuche es mit einem anderen Kürzel oder Namen.");

        await fall.WennMiAnlegtAsync();

        await fall.DannIstDerAgentStillgelegtAsync();
        await fall.DannIstNochKeineAufgabeAngelegtAsync();
    }

    [TestCase(320, false)]
    [TestCase(320, true)]
    [TestCase(360, false)]
    [TestCase(360, true)]
    public async Task Wenn_25_Personen_passen_dann_bleiben_20_Treffer_auch_auf_schmalem_Bildschirm_erreichbar(int breite, bool dunkel)
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMit25PassendenPersonenAsync(breite, dunkel);

        await fall.WennMiDasSuchstueckAnhaengtAsync("ent");

        await fall.DannWirdAngesagtAsync("Mehr als 20 Treffer. Die ersten 20 werden angezeigt. Grenze die Suche ein.");
        await fall.DannSind20TrefferErreichbarAsync();
    }

    [TestCase(503)]
    [TestCase(0)]
    public async Task Wenn_die_Suche_ausfaellt_dann_kann_mi_bekannte_Kuerzel_weiter_senden(int status)
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenDieSucheFaelltAusAsync(status);

        await fall.WennMiDasSuchstueckAnhaengtAsync("ent");

        await fall.DannWirdAngesagtAsync("Die Suche ist gerade nicht erreichbar. Du kannst bekannte Kürzel trotzdem eingeben.");
        await fall.WennMiZustaendigeEintraegtAsync("mi, entw");
        await fall.WennMiAnlegtAsync();
        await fall.DannTraegtDieKarteAsync("entw mi");
    }

    [Test]
    public async Task Wenn_die_Sitzung_bei_der_Suche_nicht_mehr_gilt_dann_erscheint_die_Anmeldeseite()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenDieSucheFaelltAusAsync(401);

        await fall.WennMiDasSuchstueckAnhaengtAsync("ent");

        await fall.DannIstDerDialogGeschlossenAsync();
        await fall.DannIstDieAnmeldeseiteSichtbarAsync();
    }

    [Test]
    public async Task Wenn_ein_Personenname_wie_Markup_aussieht_dann_bleibt_er_Text()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitEinemNamenMitWinkelklammernAsync();

        await fall.WennMiDasSuchstueckAnhaengtAsync("img");

        await fall.DannErscheintDerNameAlsTextAsync();
    }

    [Test]
    public async Task Wenn_eine_alte_Suchantwort_spaeter_eintrifft_dann_bleiben_die_neuen_Treffer()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenDieSucheNachEWirdAufgehaltenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("e");
        await fall.DannIstDieSucheNachEUnterwegsAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ent");
        await fall.DannErscheinenDieDreiTrefferAsync();

        await fall.WennDieAntwortZuEAnkommtAsync();

        await fall.DannErscheinenDieDreiTrefferAsync();
    }

    [Test]
    public async Task Wenn_mi_das_Suchstueck_aendert_dann_verschwindet_die_alte_Auswahl_vor_der_neuen_Antwort()
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenDieSucheNachEWirdAufgehaltenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("ent");
        await fall.DannErscheinenDieDreiTrefferAsync();

        await fall.WennMiDasSuchstueckAnhaengtAsync("e");
        await fall.DannIstDieSucheNachEUnterwegsAsync();

        await fall.DannIstDieAuswahlGeschlossenAsync("mi, e");
        await fall.DannWirdAngesagtAsync("");
        await fall.WennDieAntwortZuEAnkommtAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_bei_laufender_Suche_abbricht_oder_anlegt_dann_kehrt_die_Auswahl_nicht_zurueck(bool anlegen)
    {
        await using var fall = await ZustaendigeWaehlen.GegebenMiMitKollegenAsync();
        await fall.GegebenDieSucheNachEWirdAufgehaltenAsync();
        await fall.WennMiDasSuchstueckAnhaengtAsync("e");
        await fall.DannIstDieSucheNachEUnterwegsAsync();

        await fall.WennMiDenWartezustandVerlaesstAsync(anlegen);
        await fall.WennDieAntwortZuEAnkommtAsync();

        await fall.DannBleibtDieAuswahlZurueckgesetztAsync(anlegen);
    }
}
