using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class BenutzerEreignisMigrationTests
{
    [Test]
    public async Task Wenn_die_Migration_eingespielt_ist_dann_hat_das_Benutzerereignis_eine_Nummer_und_ist_unveraenderlich()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UtcNow);
        const string anhaengen = """
            INSERT INTO dbo.BenutzerEreignis (BetroffenerBenutzerId, Zeitpunkt, GeschriebenAm, Nachgetragen, Art)
                 VALUES (42, {ts '2026-12-01 10:00:00'}, {ts '2026-12-01 10:00:00'}, 0, 'test');
            """;

        await Datenbank.FuehreAusAsync(verbindung, anhaengen);

        var nummer = await Datenbank.LiesWertAsync(verbindung, "SELECT Nr FROM dbo.BenutzerEreignis");
        var sequenz = await Datenbank.LiesWertAsync(verbindung,
            "SELECT CONVERT(BIGINT, current_value) FROM sys.sequences WHERE name = 'EreignisNr';");
        Assert.That(nummer, Is.EqualTo(sequenz).And.GreaterThan(0));
        var update = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung,
            "UPDATE dbo.BenutzerEreignis SET Art = 'aenderung';"));
        var delete = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung,
            "DELETE FROM dbo.BenutzerEreignis;"));
        var frueherGeschrieben = anhaengen.Replace("10:00:00'}, 0", "09:59:59'}, 0", StringComparison.Ordinal);
        var zeitfehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, frueherGeschrieben));
        Assert.That(update?.Number, Is.EqualTo(50001));
        Assert.That(delete?.Number, Is.EqualTo(50001));
        Assert.That(zeitfehler?.Number, Is.EqualTo(547));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BenutzerEreignis WHERE Art = 'test';"), Is.EqualTo(1));
    }
}
