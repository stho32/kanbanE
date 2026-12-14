using System.Data;
using KanbanE.BL.Aufgaben.Commits;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B1397 (R00138, ADR-0092 Festlegung 1; Angriffsmatrix I0122 F1, F6, F7): die Tabelle hält per Primärschlüssel zu Aufgabe und Anwendung, und ihr CHECK
// lehnt genau die Hashes ab, die Commitverweis.Pruefe ablehnt.
[TestFixture]
public sealed class AufgabeCommitMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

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

    [Test]
    public async Task Wenn_die_Migration_eingespielt_ist_dann_zeigt_die_Tabelle_per_Primaerschluessel_ohne_Kaskade_und_traegt_Eindeutigkeit_und_Index()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(f.name, '>', OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id),
                              '|', f.delete_referential_action_desc) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY f.name)
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.parent_object_id = OBJECT_ID(N'dbo.AufgabeCommit');
            """);
        Assert.That(verweise, Is.EqualTo("FK_AufgabeCommit_Anwendung>Anwendung.Id|NO_ACTION;FK_AufgabeCommit_Aufgabe>Aufgabe.Id|NO_ACTION"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(i.name, ':', i.is_primary_key, ':', i.is_unique_constraint, ':', i.is_unique) COLLATE DATABASE_DEFAULT, ';')
                   WITHIN GROUP (ORDER BY i.name)
              FROM sys.indexes i
             WHERE i.object_id = OBJECT_ID(N'dbo.AufgabeCommit');
            """), Is.EqualTo("IX_AufgabeCommit_Anwendung:0:0:0;PK_AufgabeCommit:1:0:1;UQ_AufgabeCommit_Verweis:0:1:1"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal)
              FROM sys.index_columns ic
              JOIN sys.columns       c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
             WHERE ic.object_id = OBJECT_ID(N'dbo.AufgabeCommit')
               AND ic.index_id = INDEXPROPERTY(ic.object_id, N'IX_AufgabeCommit_Anwendung', 'IndexId');
            """), Is.EqualTo("AnwendungId,AufgabeId"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung,
            "SELECT collation_name FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeCommit') AND name = N'Hash';"),
            Is.EqualTo("Latin1_General_100_BIN2"));
    }

    [Test]
    public async Task Wenn_eine_Anwendung_Commit_Verweis_ist_dann_scheitert_ihr_Loeschen_am_Fremdschluessel()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegeHashEinAsync(verbindung, "3f2a9c1");

        var loeschen = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.Anwendung;"));
        var doppelt = Assert.ThrowsAsync<SqlException>(() => FuegeHashEinAsync(verbindung, "3f2a9c1", nr: 2));

        Assert.That(loeschen!.Number, Is.EqualTo(547));
        Assert.That(doppelt!.Number, Is.EqualTo(2627), "UNIQUE (AufgabeId, AnwendungId, Hash) als zweite Linie");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeCommit;"), Is.EqualTo(1));
    }

    [Test]
    public async Task F6_Wenn_ein_Hash_die_Grenzen_trifft_dann_lehnt_der_CHECK_genau_ab_was_Commitverweis_Pruefe_ablehnt()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var hashes = new List<string> { "3f2a9c1", new string('a', 64), new string('a', 65), "3f2a9c", "3F2A9C1", "3f2a9C1", "3f2a9c1 ", "3f2a9c1\n", "3f2a9c1\r\n",
            " 3f2a9c1", "3f2a9c1\t", "0x3f2a9c1", "3f2a9cl", "3f2a9c1-", "1234567", "abcdefa", "3f2a9c1\u0000", "3f2a9c1 " };
        for (var code = 0; code <= 0x7F; code++)
        {
            hashes.Add("3" + (char)code + "2a9c1");
        }

        // Nicht-ASCII-Zeichen bildet die Umwandlung in VARCHAR auf ähnliche ASCII-Zeichen ab (１ wird 1); darum stehen sie nur bei der Regel, nie vor der Datenbank.
        string[] nichtAscii = ["１23f2a9c1", "٣f2a9c1", "3f2a9c1\u200B", "ｆ23f2a9c1"];
        Assert.That(nichtAscii.Select(hash => Commitverweis.Pruefe("kd:" + hash)), Is.All.Null);
        var abweichungen = new List<string>();
        var angenommene = 0;
        foreach (var hash in hashes)
        {
            var regelNimmtAn = Commitverweis.Pruefe("kd:" + hash) is not null;
            var datenbankNimmtAn = await NimmtDieDatenbankAnAsync(verbindung, hash);
            if (regelNimmtAn != datenbankNimmtAn)
            {
                abweichungen.Add($"{hash.Replace("\n", "\\n")} ({(int)hash[Math.Min(1, hash.Length - 1)]:X}): Regel {regelNimmtAn}, Datenbank {datenbankNimmtAn}");
            }

            if (datenbankNimmtAn)
            {
                angenommene++;
                var zurueckgelesen = (string?)await Datenbank.LiesWertAsync(verbindung, "SELECT Hash FROM dbo.AufgabeCommit;");
                Assert.That(zurueckgelesen, Is.EqualTo(hash), "F7: gespeichert, wie er kam");
                await Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.AufgabeCommit;");
            }
        }

        Assert.That(abweichungen, Is.Empty);
        Assert.That(angenommene, Is.GreaterThan(10), "Positivkontrolle: die Datenbank nimmt an, was gültig ist");
    }

    private static async Task<bool> NimmtDieDatenbankAnAsync(string verbindung, string hash)
    {
        try
        {
            await FuegeHashEinAsync(verbindung, hash);
            return true;
        }
        catch (SqlException fehler) when (fehler.Number == 547 && fehler.Message.Contains("CK_AufgabeCommit_Hash", StringComparison.Ordinal))
        {
            return false;
        }
        catch (SqlException fehler) when (fehler.Number is 8152 or 2628)
        {
            return false;
        }
    }

    private static async Task<Testdatenbank> EingespielteWeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitAufgabeUndAnwendung);
        return datenbank;
    }

    private static async Task FuegeHashEinAsync(string verbindung, string hash, int nr = 1)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.AufgabeCommit (AufgabeId, Nr, AnwendungId, Hash)
                 SELECT a.Id, @Nr, an.Id, @Hash
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Anwendung an;
            """;
        befehl.Parameters.Add(new SqlParameter("@Nr", SqlDbType.Int) { Value = nr });
        befehl.Parameters.Add(new SqlParameter("@Hash", SqlDbType.NVarChar, 100) { Value = hash });
        await befehl.ExecuteNonQueryAsync();
    }
}
