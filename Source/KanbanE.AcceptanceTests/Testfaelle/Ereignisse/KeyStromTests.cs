using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Ereignisse;

// R00107 K1 (I0238, B1061): der Ereignisstrom öffnet mit Key und liefert dieselben Rahmen wie die Sitzung. Herzschlag 1 s, damit auf Herzschläge
// gewartet wird statt auf eine feste Pause.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KeyStromTests
{
    [Test]
    public async Task Wenn_Key_und_Sitzung_den_Strom_offen_haben_dann_bekommen_beide_dieselben_Rahmen_und_keinen_von_Personal()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannBekommenKeyUndSitzungDieselbenRahmenAsync();
    }

    [Test]
    public async Task G2_Wenn_eine_Liste_angelegt_wird_dann_melden_sich_nur_Abonnenten_mit_Sicht_auf_das_Board()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannMeldetDieListeNurAnAbonnentenMitSichtAsync();
    }
}
