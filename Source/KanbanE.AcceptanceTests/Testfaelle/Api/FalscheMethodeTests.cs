using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

[TestFixture]
[Category("Akzeptanz")]
[Category("I0213")]
public class FalscheMethodeTests
{
    [Test]
    public async Task Wenn_ein_echter_weg_gerufen_wird_dann_antwortet_er_wie_bisher()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannAntwortenDieEchtenWegeWieBisherAsync();
    }

    [Test]
    public async Task Wenn_mi_delete_benutzer_suche_und_put_boards_ruft_dann_antwortet_405_mit_allow_und_kein_board_entsteht()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannIstFalscheMethodeAnBekanntemWegEin405MitAllowAsync();
    }

    [Test]
    public async Task Wenn_ein_agent_mit_key_die_falsche_methode_ruft_dann_antwortet_405_statt_403()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannIstFalscheMethodeMitKeyEin405StattDes403Async();
    }

    [Test]
    public async Task Wenn_kein_weg_den_pfad_kennt_dann_bleibt_es_404_mit_weg_unbekannt()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannBleibtEinUnbekannterWegEin404MitKoerperAsync();
    }
}
