using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// 0043: FK_BoardKlasse_Wahl zeigt auf den Primärschlüssel der Wahl; Bestand bleibt, die Zusicherung „keine Zeile unter `keine`“ auch (ADR-0082 N1).
[TestFixture]
public sealed class BoardKlassenwahlVerweisMigrationTests
{
    private const int Verletzung = 547;
    private const int Eindeutigkeit = 2627;

    [Test]
    public async Task Wenn_0043_ueber_befuellte_Klassen_eingespielt_wird_dann_bleiben_die_Zeilen_und_der_Verweis_zeigt_auf_den_Primaerschluessel()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ziel = datenbank.Verbindungszeichenfolge;
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Nummer < 43)
            {
                vorher.Add(migration);
            }
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);
        await Datenbank.FuehreAusAsync(ziel, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'mi', N'Mira Imhof', 1, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'altsystem', 0);
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'eigene-klassen', N'Eigene', n.Id, b.AngelegtAm, b.Id, b.AngelegtAm, b.Id FROM dbo.Nummernkreis n CROSS JOIN dbo.Benutzer b;
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'keine-klassen', N'Keine', n.Id, b.AngelegtAm, b.Id, b.AngelegtAm, b.Id FROM dbo.Nummernkreis n CROSS JOIN dbo.Benutzer b;
            INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
                 SELECT bo.Id, CASE bo.Slug WHEN 'eigene-klassen' THEN 'eigene' ELSE 'keine' END, SYSDATETIMEOFFSET(), be.Id FROM dbo.Board bo CROSS JOIN dbo.Benutzer be;
            INSERT INTO dbo.Klasse (Schluessel) VALUES (N'bug');
            INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT bo.Id, k.Id, N'Fehler', 'red', 1, SYSDATETIMEOFFSET(), be.Id, SYSDATETIMEOFFSET(), be.Id
                   FROM dbo.Board bo CROSS JOIN dbo.Klasse k CROSS JOIN dbo.Benutzer be WHERE bo.Slug = 'eigene-klassen' AND k.Schluessel = N'bug';
            """);

        await new MigrationenEinspielen().EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);

        Assert.That(await Datenbank.ZaehleAsync(ziel, "SELECT COUNT(*) FROM dbo.BoardKlassenwahl;"), Is.EqualTo(2), "beide Wahlzeilen bleiben");
        Assert.That(await Datenbank.ZaehleAsync(ziel, "SELECT COUNT(*) FROM dbo.BoardKlasse WHERE Bezeichnung = N'Fehler';"), Is.EqualTo(1), "die Klassenzeile bleibt");
        Assert.That(await Datenbank.ZaehleAsync(ziel, """
            SELECT COUNT(*)
              FROM sys.foreign_keys fk
              JOIN sys.indexes      ziel ON ziel.object_id = fk.referenced_object_id AND ziel.index_id = fk.key_index_id
             WHERE fk.name = N'FK_BoardKlasse_Wahl' AND ziel.is_primary_key = 1;
            """), Is.EqualTo(1), "der Fremdschlüssel zeigt auf den Primärschlüssel");
        Assert.That(await Schemaregel.VerstoesseAsync(ziel), Is.Empty);

        await ErwarteAsync(ziel, Verletzung, """
            INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT bo.Id, k.Id, N'Fehler', 'red', 1, SYSDATETIMEOFFSET(), be.Id, SYSDATETIMEOFFSET(), be.Id
                   FROM dbo.Board bo CROSS JOIN dbo.Klasse k CROSS JOIN dbo.Benutzer be WHERE bo.Slug = 'keine-klassen';
            """, "unter `keine` gibt es keine Zeile");
        await ErwarteAsync(ziel, Verletzung, "UPDATE dbo.BoardKlassenwahl SET Quelle = 'keine' WHERE Quelle = 'eigene';",
            "die Wahl springt nicht auf `keine`, solange Zeilen daran hängen");
        await ErwarteAsync(ziel, Eindeutigkeit, """
            INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
                 SELECT w.BoardId, 'keine', SYSDATETIMEOFFSET(), w.GesetztVonBenutzerId FROM dbo.BoardKlassenwahl w WHERE w.Quelle = 'eigene';
            """, "eine Wahl je Board");
    }

    private static async Task ErwarteAsync(string ziel, int nummer, string sql, string grund)
    {
        var ex = Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => Datenbank.FuehreAusAsync(ziel, sql), grund);
        Assert.That(ex!.Number, Is.EqualTo(nummer), grund);
    }
}
