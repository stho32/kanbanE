using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Keys;

[TestFixture]
public sealed class ApiKeyMigrationTests
{
    [Test]
    public async Task Wenn_Migrationen_eingespielt_werden_dann_entsteht_ein_Speicher_ohne_Klartextspalte()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var migrationen = new MigrationenEinspielen();
        await migrationen.EinspielenAsync(verbindung, DateTimeOffset.UtcNow);
        await migrationen.EinspielenAsync(verbindung, DateTimeOffset.UtcNow);

        var spalten = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY column_id)
              FROM sys.columns
             WHERE object_id = OBJECT_ID(N'dbo.ApiKey');
            """);

        Assert.That(spalten, Is.EqualTo("Id,KeyId,BenutzerId,Name,SchluesselHash,AngelegtAm,WiderrufenAm"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.ApiKey"), Is.Zero);
    }
}
