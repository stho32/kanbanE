using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Ablage;

public sealed class AblageRepositoryTests
{
    [Test]
    public async Task MigrationLiefertEineLeereEinzeltabelle()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Ablage"), Is.Zero);
    }

    [Test]
    public async Task EinZweiterVermerkUeberschreibtDenErstenNicht()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var uhr = TimeProvider.System;
        await new Einrichtung(new BenutzerRepository(verbindung), new Zufall(), uhr).SuperadminFestlegenAsync("korrekt-pferd-42");
        var benutzerId = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer"))!;
        var repository = new BL.Ablage.AblageRepository(verbindung);
        Assert.That(await repository.LiesAsync(default), Is.Null);
        var jetzt = uhr.GetUtcNow();
        Assert.That(await repository.VermerkeAsync("/erster", benutzerId, jetzt, default), Is.True);
        Assert.That(await repository.VermerkeAsync("/zweiter", benutzerId, jetzt, default), Is.False);
        Assert.That(await new BL.Ablage.AblageRepository(verbindung).LiesAsync(default), Is.EqualTo("/erster"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Ablage"), Is.EqualTo(1));
    }

    [Test]
    public async Task FehlerNachInsertHinterlaesstKeinenVermerk()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var uhr = TimeProvider.System;
        await new Einrichtung(new BenutzerRepository(verbindung), new Zufall(), uhr).SuperadminFestlegenAsync("korrekt-pferd-42");
        var benutzerId = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer"))!;
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            CREATE TRIGGER dbo.AblageTestabbruch ON dbo.Ablage
            AFTER INSERT
            AS
            THROW 51000, 'Absichtlicher Abbruch im Test', 1;
            """;
        await befehl.ExecuteNonQueryAsync();
        var repository = new BL.Ablage.AblageRepository(verbindung);

        var fehler = Assert.ThrowsAsync<SqlException>(async () =>
            await repository.VermerkeAsync("/erster", benutzerId, uhr.GetUtcNow(), default));
        Assert.That(fehler!.Number, Is.EqualTo(51000));
        Assert.That(await repository.LiesAsync(default), Is.Null);
    }
}
