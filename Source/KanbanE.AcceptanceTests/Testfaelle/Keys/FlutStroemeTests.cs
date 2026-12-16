using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// R00161 (I0047, F0138, B1692, B1693): Ströme je Benutzer mit Reserve für die Sitzung über das echte Programm. Abnahme: Angriffsmatrix-I0047 S1–S9, S12–S14.
// Akzeptanz über den API-Treiber gegen das echte Programm; kein Browser (der Browser öffnet denselben Strom, der Weg des Hot Path ändert sich nicht).
[TestFixture]
[Category("Akzeptanz")]
public sealed class FlutStroemeTests
{
    [Test]
    public async Task Wenn_sieben_Key_Stroeme_offen_sind_dann_bekommt_die_Sitzung_noch_drei_und_der_elfte_gesamt_ist_503()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitStromgrenzen(10, 7));
        await keys.DannBleibenDreiStromplaetzeFuerDieSitzungFreiAsync();
    }

    [Test]
    public async Task Wenn_hundert_Key_Stroeme_abgebrochen_werden_dann_sind_danach_alle_sieben_Key_Plaetze_frei()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitStromgrenzen(10, 7));
        await keys.DannGibtJederAbbruchDenKeyPlatzFreiAsync();
    }

    [Test]
    public async Task Wenn_der_Superadmin_mit_dem_Key_den_achten_Strom_oeffnet_dann_ist_er_503()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitStromgrenzen(10, 7));
        await keys.DannGiltDieKeyGrenzeAuchFuerDenSuperadminAsync();
    }

    [Test]
    public async Task Wenn_ein_Key_widerrufen_wird_dann_werden_seine_Plaetze_frei_und_nicht_die_der_Sitzung()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitStromgrenzen(10, 7, herzschlag: 1));
        await keys.DannGibtDerWiderrufDieKeyPlaetzeUndNichtDieDerSitzungFreiAsync();
    }

    [Test]
    public async Task Wenn_die_Stromgrenzen_eingestellt_sind_dann_wirken_sie()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitStromgrenzen(3, 2));
        await keys.DannWirkenEingestellteStromgrenzenAsync();
    }
}
