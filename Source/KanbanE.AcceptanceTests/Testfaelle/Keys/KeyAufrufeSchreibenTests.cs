using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// R00103 K10–K15 (I0031, F0047): schreiben mit dem Key — wie die Sitzung von mi, mit den Rechten des Eigentümers, Sitzungswege bleiben zu.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KeyAufrufeSchreibenTests
{
    [Test]
    public async Task Wenn_der_Agent_auf_Entwicklung_arbeitet_dann_gelingt_jeder_Aufruf_und_die_Historie_nennt_mi()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannArbeitetDerAgentAlsMiAufEntwicklungAsync();
    }

    [Test]
    public async Task Wenn_alle_neunzehn_Schreibwege_mit_Key_und_mit_Sitzung_laufen_dann_antworten_sie_gleich_auf_Entwicklung()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannAntwortetJederSchreibwegWieDieSitzungVonMiAsync(keys.Entwicklung);
    }

    [Test]
    public async Task Wenn_alle_neunzehn_Schreibwege_mit_Key_auf_Personal_laufen_dann_antworten_sie_wie_mit_der_Sitzung_und_Personal_bleibt_unveraendert()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannAntwortetJederSchreibwegWieDieSitzungVonMiAsync(keys.FremdesBoard);
    }

    [Test]
    public async Task Wenn_die_Stufe_von_bearbeiten_auf_eingeladen_wechselt_dann_ist_das_Schreiben_mit_dem_Key_beim_naechsten_Aufruf_verboten()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannSchlaegtEinStufenwechselAufDasSchreibenDurchAsync();
    }

    [Test]
    public async Task Wenn_ein_Aufrufer_Person_oder_Kopf_mitsendet_dann_bestimmt_er_nie_wer_handelt()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannBestimmtDerKeyNieWerHandeltAsync();
    }

    [Test]
    public async Task Wenn_Herkunft_Typ_oder_Groesse_nicht_stimmen_dann_antwortet_der_Schreibweg_wie_mit_der_Sitzung()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannGeltenHerkunftTypUndGroesseWieBeiDerSitzungAsync();
    }

    [Test]
    public async Task Wenn_ein_Elternobjekt_aus_einem_fremden_Board_im_Pfad_oder_Koerper_steht_dann_ist_es_wie_mit_der_Sitzung_abgewiesen()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannVermischtKeinFremdesElternobjektAsync();
    }

    [Test]
    public async Task Wenn_der_Key_eine_Person_anlegt_dann_sind_nur_Agenten_erlaubt()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannLegtDerKeyNurAgentenAnAsync();
    }

    [Test]
    public async Task Wenn_ein_Key_unter_Passwortpflicht_schreibt_dann_ist_jeder_Schreibweg_403_mit_dem_Code_der_Pflicht()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannSperrtDiePasswortpflichtAuchDieSchreibwegeAsync();
    }

    [Test]
    public async Task Wenn_ein_falscher_Ausweis_einen_der_neunzehn_Schreibwege_ruft_dann_kommt_dieselbe_401_mit_dem_Schema()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannAntwortetJederSchreibwegAufFalscheAusweiseGleichAsync();
    }

    [Test]
    public async Task Wenn_ein_Key_Ausweis_Rechte_oder_Instanz_aendern_will_dann_ist_es_403_vor_dem_Koerper_und_nichts_ist_geaendert()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannBleibenAusweisRechteUndInstanzMitKeyZuAsync();
    }
}
