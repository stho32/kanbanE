using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

[TestFixture]
[Category("Akzeptanz")]
[Category("I0034")]
public class FehlerformUmgebungTests
{
    [TestCase("ASPNETCORE_ENVIRONMENT", "Development")]
    [TestCase("DOTNET_ENVIRONMENT", "Development")]
    [TestCase("ASPNETCORE_ENVIRONMENT", "Staging")]
    public async Task Wenn_der_betreiber_eine_andere_umgebung_setzt_dann_laeuft_das_programm_in_production_und_antwortet_mit_json(string name, string wert)
    {
        await using var lauf = await FehlerformUmgebung.GegebenEineInstanzMitUmgebungAsync(new Dictionary<string, string> { [name] = wert });

        lauf.DannLaeuftDasProgrammInDerUmgebungProduction();
        await lauf.DannAntwortetEinAbgeschnittenerKoerperMit400JsonStattMitEinerFehlerseiteAsync();
    }

    [Test]
    public async Task Wenn_beide_variablen_development_sind_dann_laeuft_das_programm_in_production()
    {
        var umgebung = new Dictionary<string, string> { ["ASPNETCORE_ENVIRONMENT"] = "Development", ["DOTNET_ENVIRONMENT"] = "Development" };
        await using var lauf = await FehlerformUmgebung.GegebenEineInstanzMitUmgebungAsync(umgebung);

        lauf.DannLaeuftDasProgrammInDerUmgebungProduction();
        await lauf.DannAntwortetEinAbgeschnittenerKoerperMit400JsonStattMitEinerFehlerseiteAsync();
    }
}
