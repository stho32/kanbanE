using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0570 (R00049; Angriffsmatrix I0105 D4, U2, U3, L6): Kommentare zeigen per Primärschlüssel auf Aufgabe, Benutzer und Person; der Text
// fasst 20 000 Codepunkte außerhalb der Grundebene; jedes UPDATE und MERGE einer Kommentarzeile scheitert, DELETE bleibt für I0112.
[TestFixture]
public sealed class AufgabeKommentarMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private const string MiMitAufgabe = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), N'Login reparieren', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;
        """;

    private const string Zeile = "SELECT CONCAT(Text, '|', BenutzerId, '|', PersonId, '|', FORMAT(Zeitpunkt, 'O')) FROM dbo.AufgabeKommentar;";

    [Test]
    public async Task D4_Wenn_20000_Codepunkte_ausserhalb_der_Grundebene_kommen_dann_passen_sie_und_ein_Zeichen_mehr_scheitert_am_Check()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var zwanzigtausend = string.Concat(Enumerable.Repeat("😀", 20_000));

        await FuegeKommentarEinAsync(verbindung, zwanzigtausend);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Text FROM dbo.AufgabeKommentar;"), Is.EqualTo(zwanzigtausend));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT DATALENGTH(Text) FROM dbo.AufgabeKommentar;"), Is.EqualTo(80_000L));
        var zuLang = Assert.ThrowsAsync<SqlException>(() => FuegeKommentarEinAsync(verbindung, zwanzigtausend + "a"));
        Assert.That(zuLang!.Message, Does.Contain("CK_AufgabeKommentar_Text"));
        var leer = Assert.ThrowsAsync<SqlException>(() => FuegeKommentarEinAsync(verbindung, ""));
        Assert.That(leer!.Message, Does.Contain("CK_AufgabeKommentar_Text"));
    }

    [Test]
    public async Task U2_Wenn_eine_Kommentarzeile_geaendert_werden_soll_dann_wirft_jede_Form_und_die_Zeile_bleibt()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegeKommentarEinAsync(verbindung, "Erster");
        var vorher = await Datenbank.LiesWertAsync(verbindung, Zeile);
        string[] aenderungen =
        [
            "UPDATE dbo.AufgabeKommentar SET Text = N'x';",
            "UPDATE dbo.AufgabeKommentar SET Text = Text;",
            "UPDATE dbo.AufgabeKommentar SET PersonId = PersonId + 0;",
            "UPDATE dbo.AufgabeKommentar SET Zeitpunkt = SYSDATETIMEOFFSET();",
            """
            MERGE dbo.AufgabeKommentar AS ziel
            USING (SELECT Id FROM dbo.AufgabeKommentar) AS quelle ON ziel.Id = quelle.Id
             WHEN MATCHED THEN UPDATE SET Text = N'gemergt';
            """
        ];

        foreach (var aenderung in aenderungen)
        {
            var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, aenderung), aenderung);
            Assert.That(fehler!.Number, Is.EqualTo(50001), aenderung);
        }

        Assert.That(await Datenbank.LiesWertAsync(verbindung, Zeile), Is.EqualTo(vorher));
        await FuegeKommentarEinAsync(verbindung, "Zweiter");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeKommentar;"), Is.EqualTo(2), "Positivkontrolle: INSERT gelingt");
    }

    [Test]
    public async Task L6_Wenn_der_Kommentar_gespeichert_ist_dann_zeigen_alle_Verweise_auf_Primaerschluessel_ohne_Kaskade_und_der_Index_traegt_die_Seiten()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(f.name, '>', OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id),
                              '|', f.delete_referential_action_desc) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY f.name)
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.parent_object_id = OBJECT_ID(N'dbo.AufgabeKommentar');
            """);
        var index = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(COL_NAME(ic.object_id, ic.column_id), ',') WITHIN GROUP (ORDER BY ic.key_ordinal)
              FROM sys.indexes       i
              JOIN sys.index_columns ic ON ic.object_id = i.object_id
                                       AND ic.index_id  = i.index_id
             WHERE i.object_id = OBJECT_ID(N'dbo.AufgabeKommentar')
               AND i.name      = N'IX_AufgabeKommentar_Aufgabe';
            """);

        Assert.That(verweise, Is.EqualTo("FK_AufgabeKommentar_Aufgabe>Aufgabe.Id|NO_ACTION;FK_AufgabeKommentar_Benutzer>Benutzer.Id|NO_ACTION;"
            + "FK_AufgabeKommentar_Person>Person.Id|NO_ACTION"));
        Assert.That(index, Is.EqualTo("AufgabeId,Id"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeKommentar') AND name LIKE N'%Kuerzel%';"), Is.Zero);
    }

    private static async Task<Testdatenbank> EingespielteWeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitAufgabe);
        return datenbank;
    }

    private static async Task FuegeKommentarEinAsync(string verbindung, string text)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, BenutzerId, PersonId)
                 SELECT a.Id, @Text, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), b.Id, b.PersonId
                   FROM dbo.Aufgabe  a
                  CROSS JOIN dbo.Benutzer b;
            """;
        befehl.Parameters.Add(new SqlParameter("@Text", System.Data.SqlDbType.NVarChar, -1) { Value = text });
        await befehl.ExecuteNonQueryAsync();
    }
}
