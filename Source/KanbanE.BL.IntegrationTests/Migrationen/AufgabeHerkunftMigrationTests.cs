using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0533 (R00047): die Herkunft zeigt per Primärschlüssel auf Aufgabe und Anwendung; der Verweis wird binär verglichen
// (Angriffsmatrix I0108 E5, E6, R2) — die Projekt-Kollation ist CI und würde I0007/i0007 gleichsetzen.
[TestFixture]
public sealed class AufgabeHerkunftMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private const string MiMitAufgabeUndAnwendung = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), N'Login reparieren', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;

        INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'kd', N'kanbanD', SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;
        """;

    // Paare, die die Projekt-Kollation (CI, AS) gleichsetzt oder Unicode-normalisiert zusammenfasst — binär sind es je zwei.
    private static readonly string[][] BinaerVerschiedenePaare =
    [
        ["I0007", "i0007"], ["Straße", "STRASSE"], ["é", "é"], ["ab", "ａｂ"], ["fi", "ﬁ"], ["σ", "ς"], ["あ", "ア"], ["I0007", "І0007"]
    ];

    [Test]
    public async Task Wenn_Verweise_sich_nur_binaer_unterscheiden_dann_sind_es_zwei_Zeilen_und_ein_gleicher_wird_abgewiesen()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        foreach (var paar in BinaerVerschiedenePaare)
        {
            await FuegeHerkunftEinAsync(verbindung, paar[0]);
            await FuegeHerkunftEinAsync(verbindung, paar[1]);
            Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeHerkunft;"), Is.EqualTo(2), string.Join("|", paar));
            await Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.AufgabeHerkunft;");
        }

        await FuegeHerkunftEinAsync(verbindung, "I0007");
        var doppelt = Assert.ThrowsAsync<SqlException>(() => FuegeHerkunftEinAsync(verbindung, "I0007"));
        Assert.That(doppelt!.Number, Is.EqualTo(2627));
    }

    [Test]
    public async Task Wenn_ein_Verweis_100_Zeichen_ausserhalb_der_Grundebene_hat_dann_passt_er_Zeichen_fuer_Zeichen()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var hundertLachende = string.Concat(Enumerable.Repeat("😀", 100));

        await FuegeHerkunftEinAsync(verbindung, hundertLachende);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Verweis FROM dbo.AufgabeHerkunft;"), Is.EqualTo(hundertLachende));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT DATALENGTH(Verweis) FROM dbo.AufgabeHerkunft;"), Is.EqualTo(400));
        var leer = Assert.ThrowsAsync<SqlException>(() => FuegeHerkunftEinAsync(verbindung, ""));
        Assert.That(leer!.Message, Does.Contain("CK_AufgabeHerkunft_Verweis"));
    }

    [Test]
    public async Task Wenn_eine_Anwendung_Herkunft_ist_dann_scheitert_ihr_Loeschen_am_Fremdschluessel_ohne_Kaskade_und_beide_zeigen_auf_Primaerschluessel()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegeHerkunftEinAsync(verbindung, "I0007");

        var loeschen = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.Anwendung;"));

        Assert.That(loeschen!.Number, Is.EqualTo(547));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeHerkunft;"), Is.EqualTo(1), "nie mitgelöscht");
        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(f.name, '>', OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id),
                              '|', f.delete_referential_action_desc) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY f.name)
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.parent_object_id = OBJECT_ID(N'dbo.AufgabeHerkunft');
            """);
        Assert.That(verweise, Is.EqualTo("FK_AufgabeHerkunft_Anwendung>Anwendung.Id|NO_ACTION;FK_AufgabeHerkunft_Aufgabe>Aufgabe.Id|NO_ACTION"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung,
            "SELECT collation_name FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeHerkunft') AND name = N'Verweis';"),
            Is.EqualTo("Latin1_General_100_BIN2"));
    }

    private static async Task<Testdatenbank> EingespielteWeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitAufgabeUndAnwendung);
        return datenbank;
    }

    private static async Task FuegeHerkunftEinAsync(string verbindung, string verweis)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
                 SELECT a.Id, an.Id, @Verweis
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Anwendung an;
            """;
        befehl.Parameters.Add(new SqlParameter("@Verweis", System.Data.SqlDbType.NVarChar, 200) { Value = verweis });
        await befehl.ExecuteNonQueryAsync();
    }
}
