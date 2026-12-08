using KanbanE.BL.Boardkopie;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boardkopie;

[TestFixture]
public sealed class BoardteileTests
{
    [Test]
    public async Task Wenn_die_Datenbank_migriert_ist_dann_sind_alle_Boardteile_und_Kopierspalten_deklariert()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();

        var befunde = await BefundeAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    [Test]
    public async Task Wenn_Tabelle_oder_Kopierspalte_dazukommt_dann_meldet_der_Waechter_beide_Luecken()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            CREATE TABLE dbo.BoardProbe (BoardId INT NOT NULL);
            CREATE TABLE dbo.FremdschluesselProbe (Vorlage INT REFERENCES dbo.Board(Id));
            ALTER TABLE dbo.Spalte ADD Kopierprobe INT NULL;
            """);

        var befunde = await BefundeAsync(verbindung);

        Assert.That(befunde, Is.EquivalentTo(new[]
        {
            "dbo.BoardProbe: Eintrag in Boardteile fehlt — kopieren oder Grund nennen",
            "dbo.FremdschluesselProbe: Eintrag in Boardteile fehlt — kopieren oder Grund nennen",
            "dbo.Spalte.Kopierprobe: nicht als kopiert oder ersetzt deklariert"
        }));
    }

    private static async Task<string[]> BefundeAsync(string verbindung)
    {
        var schema = await LiesKopierschemaAsync(verbindung);
        var spaltenJeTabelle = schema.ToLookup(zeile => zeile.Tabelle, zeile => zeile.Spalte, StringComparer.Ordinal);
        var teile = Boardteile.Alle().ToDictionary(teil => teil.Tabelle, StringComparer.Ordinal);
        var befunde = new List<string>();
        foreach (var tabelle in spaltenJeTabelle)
        {
            var istDeklariert = teile.TryGetValue(tabelle.Key, out var teil);
            if (!istDeklariert)
            {
                befunde.Add($"{tabelle.Key}: Eintrag in Boardteile fehlt — kopieren oder Grund nennen");
            }

            if (teil is KopierterBoardteil kopiert)
            {
                PruefeSpalten(kopiert, tabelle, befunde);
            }
        }

        foreach (var teil in teile.Values)
        {
            var fehltTabelle = !spaltenJeTabelle.Contains(teil.Tabelle);
            if (fehltTabelle)
            {
                befunde.Add($"{teil.Tabelle}: deklarierter Boardteil fehlt im Schema");
            }

            var fehltGrund = teil is NichtKopiert ausgenommen && string.IsNullOrWhiteSpace(ausgenommen.Grund);
            if (fehltGrund)
            {
                befunde.Add($"{teil.Tabelle}: Grund fürs Nichtkopieren fehlt");
            }
        }

        return befunde.ToArray();
    }

    private static void PruefeSpalten(KopierterBoardteil teil, IEnumerable<string> imSchema, List<string> befunde)
    {
        var deklariert = teil.DeklarierteSpalten().ToArray();
        befunde.AddRange(imSchema.Except(deklariert).Select(spalte => $"{teil.Tabelle}.{spalte}: nicht als kopiert oder ersetzt deklariert"));
        befunde.AddRange(deklariert.Except(imSchema).Select(spalte => $"{teil.Tabelle}.{spalte}: fehlt im Schema"));
        var doppelte = deklariert.GroupBy(spalte => spalte).Where(gruppe => gruppe.Count() > 1);
        befunde.AddRange(doppelte.Select(gruppe => $"{teil.Tabelle}.{gruppe.Key}: mehrfach deklariert"));
    }

    private static Task<List<(string Tabelle, string Spalte)>> LiesKopierschemaAsync(string verbindung)
    {
        const string sql = """
            SELECT s.name + N'.' + t.name, c.name
              FROM sys.tables t
              JOIN sys.schemas s ON s.schema_id = t.schema_id
              JOIN sys.columns c ON c.object_id = t.object_id
             WHERE t.object_id = OBJECT_ID(N'dbo.Board')
                OR EXISTS
                   (
                       SELECT 1
                         FROM sys.columns k
                        WHERE k.object_id = t.object_id
                          AND k.name = N'BoardId'
                   )
                OR EXISTS
                   (
                       SELECT 1
                         FROM sys.foreign_keys fk
                        WHERE fk.parent_object_id = t.object_id
                          AND fk.referenced_object_id = OBJECT_ID(N'dbo.Board')
                   );
            """;
        return new SqlZugriff().MitVerbindungAsync(verbindung,
            db => db.LiesAsync(sql, [], leser => (leser.GetString(0), leser.GetString(1)), CancellationToken.None));
    }
}
