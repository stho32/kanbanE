using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0614 (R00052, Angriffsmatrix I0199 F7–F9): der Auslöser „Kürzel fest“ fällt, das Register aller je vergebenen Kürzel
// hält jedes Kürzel in der Datenbank fest — für jeden Schreibweg auf dbo.Person, auch einen künftigen.
[TestFixture]
public sealed class KuerzelregisterMigrationTests
{
    private const string Namensende = "_kuerzel_aenderbar.sql";

    [Test]
    public async Task Wenn_pk_in_pko_geaendert_wird_dann_gelingt_es_und_pk_ist_fuer_jede_Person_und_jeden_Weg_gesperrt()
    {
        await using var datenbank = await EingespielteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegePersonEinAsync(verbindung, "pk");
        await FuegePersonEinAsync(verbindung, "entw");

        await Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Person SET Kuerzel = N'pko' WHERE Kuerzel = N'pk';");

        Assert.That(await RegisterAsync(verbindung), Is.EqualTo("entw|entw,pk|pko,pko|pko"), "Kürzel|heutiges Kürzel derselben Person");
        var anlegen = Assert.ThrowsAsync<SqlException>(() => FuegePersonEinAsync(verbindung, "pk"));
        var andererWechsel = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Person SET Kuerzel = N'pk' WHERE Kuerzel = N'entw';"));
        var rueckkehr = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Person SET Kuerzel = N'pk' WHERE Kuerzel = N'pko';"));
        var tausch = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            UPDATE dbo.Person
               SET Kuerzel = CASE Kuerzel WHEN N'pko' THEN N'entw' ELSE N'pko' END
             WHERE Kuerzel IN (N'pko', N'entw');
            """));
        foreach (var fehler in new[] { anlegen, andererWechsel, rueckkehr, tausch })
        {
            Assert.That(fehler!.Number, Is.EqualTo(2627));
            Assert.That(fehler.Message, Does.Contain("UQ_Kuerzelregister_Kuerzel").Or.Contain("UQ_Person_Kuerzel"));
        }

        Assert.That(anlegen!.Message, Does.Contain("UQ_Kuerzelregister_Kuerzel"), "die Sperre sitzt im Register, nicht in dbo.Person");
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(Kuerzel, ',') WITHIN GROUP (ORDER BY Kuerzel) FROM dbo.Person"),
            Is.EqualTo("entw,pko"));
    }

    [Test]
    public async Task Wenn_nur_der_Name_oder_die_Stilllegung_geaendert_wird_dann_entsteht_kein_Registereintrag()
    {
        await using var datenbank = await EingespielteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegePersonEinAsync(verbindung, "jb");

        await Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Person SET Name = N'Jonas Berger', StillgelegtAm = SYSDATETIMEOFFSET();");
        await Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Person SET Kuerzel = Kuerzel;");

        Assert.That(await RegisterAsync(verbindung), Is.EqualTo("jb|jb"));
    }

    [Test]
    public async Task Wenn_der_Katalog_gelesen_wird_dann_fehlt_der_alte_Ausloeser_und_das_Register_ist_binaer_eindeutig_mit_Id_als_Schluessel()
    {
        await using var datenbank = await EingespielteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var objekte = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY name)
              FROM sys.objects
             WHERE name IN (N'TR_Person_KuerzelFest', N'TR_Person_Kuerzelregister', N'PK_Kuerzelregister', N'UQ_Kuerzelregister_Kuerzel',
                            N'FK_Kuerzelregister_Person', N'FK_Kuerzelregister_AbgeloestVon')
            """);
        var spalte = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(c.collation_name COLLATE DATABASE_DEFAULT, '|', c.max_length, '|', kc.type COLLATE DATABASE_DEFAULT)
              FROM sys.columns         c
              JOIN sys.index_columns   ic ON ic.object_id = c.object_id
                                         AND ic.column_id = c.column_id
              JOIN sys.key_constraints kc ON kc.parent_object_id = c.object_id
                                         AND kc.unique_index_id = ic.index_id
             WHERE c.object_id = OBJECT_ID(N'dbo.Kuerzelregister')
               AND c.name = N'Kuerzel'
            """);

        Assert.That(objekte, Is.EqualTo("FK_Kuerzelregister_AbgeloestVon,FK_Kuerzelregister_Person,PK_Kuerzelregister,TR_Person_Kuerzelregister,UQ_Kuerzelregister_Kuerzel"));
        Assert.That(spalte, Is.EqualTo("Latin1_General_100_BIN2|16|UQ"), "Kollation, NVARCHAR(8), UNIQUE-Bedingung (2627, nicht Index 2601)");
    }

    [Test]
    public async Task Wenn_der_Bestand_mit_stillgelegter_Person_und_Ziffernkuerzel_migriert_wird_dann_ist_jedes_heutige_Kuerzel_vergeben()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorAsync(verbindung);
        await FuegePersonEinAsync(verbindung, "jb");
        await FuegePersonEinAsync(verbindung, "7");
        await Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Person SET StillgelegtAm = SYSDATETIMEOFFSET() WHERE Kuerzel = N'jb';");
        var vorher = await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Person");

        var bericht = await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);
        var zweiter = await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);

        Assert.That(bericht.AnzahlEingespielt, Is.GreaterThanOrEqualTo(1));
        Assert.That(zweiter.AnzahlEingespielt, Is.Zero, "zweiter Lauf spielt nichts ein");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Person"), Is.EqualTo(vorher));
        Assert.That(await RegisterAsync(verbindung), Is.EqualTo("7|7,jb|jb"));
        var neu = Assert.ThrowsAsync<SqlException>(() => FuegePersonEinAsync(verbindung, "jb"));
        Assert.That(neu!.Number, Is.EqualTo(2627));
    }

    internal static async Task<Testdatenbank> EingespielteDatenbankAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        return datenbank;
    }

    private static async Task SpieleEinBisVorAsync(string verbindung)
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Name.EndsWith(Namensende, StringComparison.Ordinal))
            {
                break;
            }

            vorher.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(verbindung, DateTimeOffset.Now);
    }

    private static async Task<string?> RegisterAsync(string verbindung) =>
        (string?)await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(r.Kuerzel COLLATE Latin1_General_100_BIN2, '|', p.Kuerzel COLLATE Latin1_General_100_BIN2), ',') WITHIN GROUP (ORDER BY r.Kuerzel)
              FROM dbo.Kuerzelregister r
              JOIN dbo.Person          p ON p.Id = r.PersonId
            """);

    private static async Task FuegePersonEinAsync(string verbindung, string kuerzel)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (@Kuerzel, N'Probe', 2, SYSDATETIMEOFFSET())
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        await befehl.ExecuteNonQueryAsync();
    }
}
