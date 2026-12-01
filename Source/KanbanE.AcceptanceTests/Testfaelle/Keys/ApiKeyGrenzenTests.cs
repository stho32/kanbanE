using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

[TestFixture]
[Category("Akzeptanz")]
public sealed class ApiKeyGrenzenTests
{
    [Test]
    public async Task Wenn_Herkunft_oder_Medientyp_nicht_stimmen_dann_entsteht_kein_Key()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await keys.DannBleibenHerkunftUndKoerpergrenzenWirksamAsync();
    }

    [Test]
    public async Task Wenn_ein_Aufrufer_Serverfelder_mitsendet_dann_bestimmen_sie_nicht_den_neuen_Key()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannBestimmtDerServerDieAnlagefelderAsync();
    }

    [Test]
    public async Task Wenn_Key_Pflegewege_beschrieben_werden_dann_sind_Liste_und_Anlage_auffindbar()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannSindDiePflegewegeBeschriebenAsync();
    }

    [Test]
    public async Task Wenn_Pfad_oder_Methode_variieren_dann_wird_daraus_kein_Key_Weg()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await keys.DannBleibenPfadUndMethodenvariantenGeschlossenAsync();
    }
}
