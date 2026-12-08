using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Ereignisse;

// R00107 K13 (I0238, B1062): `strom.geoeffnet` und `strom.beendet` nennen den Zugang und beim Key die keyId, nie ein Geheimnis.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KeyStromProtokollTests
{
    [Test]
    public async Task Wenn_ein_Key_Strom_endet_dann_nennt_das_Protokoll_Zugang_und_keyId_aber_kein_Geheimnis()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannNenntDasProtokollZugangUndKeyIdAberKeinGeheimnisAsync();
    }
}
