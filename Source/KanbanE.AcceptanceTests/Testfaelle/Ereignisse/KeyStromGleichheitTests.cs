using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Ereignisse;

// R00107 K9–K12 (I0238, B1064): dieselbe 401 für jeden falschen Ausweis, Reihenfolge Ausweis → Passwortpflicht → Sichtbarkeit, gemeinsame Plätze.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KeyStromGleichheitTests
{
    [Test]
    public async Task Wenn_der_Ausweis_falsch_ist_dann_antwortet_der_Strom_immer_gleich_mit_401_und_kein_Zustand_aendert_sich()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannAntwortetDerStromAufFalscheAusweiseImmerGleichMit401Async();
    }

    [Test]
    public async Task Wenn_der_Key_kein_Recht_hat_oder_die_Pflicht_gilt_dann_gilt_die_Reihenfolge_Ausweis_Passwortpflicht_Sichtbarkeit()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        await keys.DannGiltAmStromDieReihenfolgeAusweisPasswortpflichtSichtbarkeitAsync();
    }

    [Test]
    public async Task Wenn_ein_Key_und_die_Sitzung_je_Plaetze_belegen_dann_teilen_sich_beide_die_zehn_Plaetze_des_Benutzers()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannTeilenKeyUndSitzungDieZehnPlaetzeAsync();
    }

    [Test]
    public async Task Wenn_eine_Anfrage_einen_kuerzeren_Takt_verlangt_dann_bleibt_der_Takt_der_des_Starts()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(30));
        await keys.DannLaesstSichDerTaktNichtVonAussenSetzenAsync();
    }
}
