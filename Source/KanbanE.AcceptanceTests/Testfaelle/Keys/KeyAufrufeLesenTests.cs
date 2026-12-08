using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// R00103 K1–K4, K16 (I0031, F0046): lesen mit dem Key, Rechte des Eigentümers, immer dieselbe 401 mit dem Schema.
// Akzeptanz über den API-Treiber gegen das echte Programm; kein Browser (kein Browser-Eigenes, die Seite prüft die Beschreibungsprüfung per HTTP).
[TestFixture]
[Category("Akzeptanz")]
public sealed class KeyAufrufeLesenTests
{
    [Test]
    public async Task Wenn_der_Key_die_Lesewege_ruft_dann_antwortet_er_wie_die_Sitzung_von_mi_und_nennt_nur_ihre_Boards()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannLiestDerKeyWieDieSitzungVonMiAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_nur_die_Endpunktliste_liest_dann_gelingt_ihm_Wer_mit_dem_Key()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannRuftEinAgentOhneVorwissenNachDerBeschreibungWerAufAsync();
    }

    [Test]
    public async Task Wenn_der_Key_des_Superadmin_liest_dann_sieht_er_alle_Boards_aber_keine_Anmeldenamen()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannSiehtDerKeyDesSuperadminWieDerSuperadminAsync();
    }

    [Test]
    public async Task Wenn_Cookie_und_Key_zusammen_kommen_dann_gilt_nur_der_Key_und_nie_ein_Rueckfall_aufs_Cookie()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannMischtKeinCookieDenKeyAsync();
    }

    [Test]
    public async Task Wenn_das_Recht_entzogen_oder_zurueckgegeben_wird_dann_wirkt_es_beim_naechsten_Aufruf_des_Keys()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannWirktEinEntzugBeimNaechstenAufrufAsync();
    }

    [Test]
    public async Task Wenn_der_Ausweis_fehlt_oder_falsch_ist_dann_antwortet_jeder_Leseweg_gleich_mit_dem_Schema()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannAntwortetJederLesewegAufFalscheAusweiseGleichAsync();
    }

    [Test]
    public async Task Wenn_das_Schema_gross_oder_klein_oder_mit_Leerraum_kommt_dann_gilt_nur_die_einfache_Form()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannGiltDasSchemaOhneRuecksichtAufGrossUndKleinAsync();
    }

    [Test]
    public async Task Wenn_ohne_Ausweis_gerufen_wird_dann_antworten_nur_die_anonymen_Wege_nicht_mit_401()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannAntwortenOhneAusweisNurDieAnonymenWegeNichtMit401Async();
    }

    [Test]
    public async Task Wenn_ein_Key_unter_Passwortpflicht_liest_dann_ist_jeder_Leseweg_403_mit_dem_Code_der_Pflicht()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannGiltDiePasswortpflichtAuchFuerKeysAsync();
    }

    [Test]
    public async Task Wenn_ein_falscher_Ausweis_einen_Schreibweg_ruft_dann_kommt_die_401_vor_dem_Koerper()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannWeistEinFalscherAusweisVorDemKoerperAbAsync();
    }

    [Test]
    public async Task Wenn_zwei_Ausweise_oder_eine_fremde_Origin_kommen_dann_gilt_kein_Ausweis_und_es_gibt_kein_CORS()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannBleibenZweiAusweiseUndFremdeOriginsOhneWirkungAsync();
    }

    [Test]
    public async Task Wenn_der_Key_in_Abfrage_Cookie_oder_anderem_Kopf_steht_dann_gilt_er_nicht()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannGiltDerKeyNurImKopfAsync();
    }
}
