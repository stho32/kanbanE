using KanbanE.BL.Ablage;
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

public sealed class AblagezeilenLesenTests
{
    [Test]
    public async Task Wenn_eine_aktuelle_und_zwei_abgeloeste_zeilen_bestehen_dann_kommt_die_aktuelle_mit_festleger_und_die_frueheren_zuletzt_abgeloest_zuerst()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var (repository, admin) = await AblageordnerTests.BereiteVorAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, $"""
            INSERT INTO dbo.Ablage (Pfad, FestgelegtAm, FestgelegtVonBenutzerId, AbgeloestAm, AbgeloestVonBenutzerId)
                 VALUES (N'/srv/b', '2026-12-01T09:00:00+00:00', {admin.Id}, '2026-12-01T10:00:00+00:00', {admin.Id}),
                        (N'/srv/a', '2026-12-01T11:00:00+00:00', {admin.Id}, NULL, NULL),
                        (N'/srv/c', '2026-12-01T10:00:00+00:00', {admin.Id}, '2026-12-01T11:00:00+00:00', {admin.Id});
            """);

        var zeilen = await repository.LiesZeilenAsync(default);

        Assert.That(zeilen.Aktuelle, Is.EqualTo(new Ablagezeile(2, "/srv/a", DateTimeOffset.Parse("2026-12-01T11:00:00+00:00"),
            new Ablagefestleger(admin.Id, "sa"), null)));
        Assert.That(Beschreibe(zeilen.Fruehere),
            Is.EqualTo(new[] { "3|/srv/c|11", "1|/srv/b|10" }));
        Assert.That(zeilen.Anzahl, Is.EqualTo(3));
    }

    [Test]
    public async Task Wenn_keine_zeile_besteht_dann_gibt_es_keine_aktuelle_und_keine_frueheren()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (repository, _) = await AblageordnerTests.BereiteVorAsync(datenbank.Verbindungszeichenfolge);

        var zeilen = await repository.LiesZeilenAsync(default);

        Assert.That(zeilen.Aktuelle, Is.Null);
        Assert.That(zeilen.Fruehere.Anzahl, Is.Zero);
    }

    private static List<string> Beschreibe(Ablagezeilen zeilen)
    {
        var beschreibungen = new List<string>();
        foreach (var zeile in zeilen)
        {
            beschreibungen.Add($"{zeile.Id}|{zeile.Pfad}|{zeile.AbgeloestAm:HH}");
        }

        return beschreibungen;
    }
}
