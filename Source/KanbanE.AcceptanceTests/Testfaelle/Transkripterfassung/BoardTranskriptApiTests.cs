using KanbanE.AcceptanceTests.Testsprache.Transkripterfassung;

namespace KanbanE.AcceptanceTests.Testfaelle.Transkripterfassung;

// B1346–B1352 (R00135, F0099 Weg, Angriffsmatrix I0082): „Transkripte erfassen“ je Board über das echte Programm. Die Wettläufe der Sperre stehen in den Integrationstests.
[TestFixture, Category("Akzeptanz")]
public sealed class BoardTranskriptApiTests
{
    [Test]
    public async Task K1_bis_K6_Wenn_ein_Administrator_waehlt_und_zuruecksetzt_dann_gilt_der_Wert_fuer_alle_und_der_Wechsel_der_Vorgabe_greift_nur_ohne_eigenen_Wert()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannGeltenLesenWaehlenZuruecksetzenUndDerWechselDerVorgabeAsync();
    }

    [Test]
    public async Task E2_Wenn_dieselbe_Wahl_zweimal_kommt_dann_wird_nichts_geschrieben_und_ein_Wert_gleich_der_Vorgabe_bleibt_ein_eigener_Wert()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannSchreibtDieselbeWahlNichtNochEinmalAsync();
    }

    [Test]
    public async Task A_Wenn_ein_Weg_abweist_dann_in_der_Reihenfolge_Anmeldung_Key_Board_Recht_Typ_Groesse_Form_und_ohne_etwas_zu_schreiben()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannWeistJederWegInDerReihenfolgeDerPruefungAbUndSchreibtNichtsAsync();
    }

    [Test]
    public async Task B_Wenn_der_Koerper_kein_einziges_Feld_erfassen_mit_Boolean_ist_dann_400_und_nie_ein_Zuruecksetzen()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannWaehltNurEinBooleanUndKeineFormSetztZurueckAsync();
    }

    [Test]
    public async Task C_Wenn_Koerper_gross_troepfelnd_oder_an_DELETE_haengen_dann_gilt_1_KiB_DELETE_liest_nie_und_der_Troepfler_haelt_keine_Sperre()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannGeltenDieGrenzeUndDeleteLiestKeinenKoerperAsync();
    }

    [Test]
    public async Task D_Wenn_eine_andere_Methode_eine_Ueberschreibung_oder_ein_Punktsegment_kommt_dann_hat_sie_keine_Wirkung_und_loescht_nie_das_Board()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannHatNurPutUndDeleteAnDerAdresseWirkungAsync();
    }

    [Test]
    public async Task H_Wenn_ein_Board_kopiert_wird_dann_traegt_die_Kopie_den_ueber_den_Weg_gesetzten_Wert_und_ohne_Wert_folgt_sie_der_Vorgabe()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannTraegtDieKopieDenWertDerVorlageAsync();
    }

    [Test]
    public async Task J_Wenn_eine_Wahl_wirkt_dann_weckt_genau_ein_Rahmen_ohne_Inhalt_und_Unveraendertes_Abweisungen_und_die_Vorgabe_wecken_nicht()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannWecktJedeWirksameWahlGenauEinmalOhneInhaltAsync();
    }

    [Test]
    public async Task Die_Beschreibung_nennt_GET_mit_Key_und_PUT_und_DELETE_nur_mit_Sitzung()
    {
        await using var welt = await BoardTranskripte.GegebenEntwicklungAsync();
        await welt.DannMeldetDieBeschreibungDieWegeMitIhrerZugangsgrenzeAsync();
    }
}
