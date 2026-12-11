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

    [Test]
    public async Task Wenn_Tabellen_nur_indirekt_zum_Board_gehoeren_dann_meldet_der_Waechter_sie()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var vorher = await BefundeAsync(verbindung);
        Assert.That(vorher, Is.Empty);

        await Datenbank.FuehreAusAsync(verbindung, """
            CREATE TABLE dbo.SpaltenverweisProbe
            (
                Id INT PRIMARY KEY,
                Herkunft INT REFERENCES dbo.Spalte(Id)
            );
            CREATE TABLE dbo.IndirekterVerweisProbe (Herkunft INT REFERENCES dbo.SpaltenverweisProbe(Id));
            CREATE TABLE dbo.BoardIdSuffixProbe (ZielBoardId INT NOT NULL);
            """);

        var nachher = await BefundeAsync(verbindung);

        Assert.That(nachher, Is.EquivalentTo(new[]
        {
            "dbo.SpaltenverweisProbe: Eintrag in Boardteile fehlt — kopieren oder Grund nennen",
            "dbo.IndirekterVerweisProbe: Eintrag in Boardteile fehlt — kopieren oder Grund nennen",
            "dbo.BoardIdSuffixProbe: Eintrag in Boardteile fehlt — kopieren oder Grund nennen"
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

            var fehltLoeschgrund = string.IsNullOrWhiteSpace(teil.BleibtBeimLoeschenWeil);
            if (fehltLoeschgrund)
            {
                befunde.Add($"{teil.Tabelle}: Grund fürs Beibehalten beim Löschen fehlt");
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

    private static async Task<(string Tabelle, string Spalte)[]> LiesKopierschemaAsync(string verbindung)
    {
        const string spaltenSql = """
            SELECT t.object_id, s.name + N'.' + t.name, c.name
              FROM sys.tables t
              JOIN sys.schemas s ON s.schema_id = t.schema_id
              JOIN sys.columns c ON c.object_id = t.object_id;
            """;
        const string fremdschluesselSql = """
            SELECT fk.parent_object_id, fk.referenced_object_id
              FROM sys.foreign_keys fk;
            """;
        return await new SqlZugriff().MitVerbindungAsync(verbindung, async db =>
        {
            var spalten = await db.LiesAsync(spaltenSql, [],
                leser => (Id: leser.GetInt32(0), Tabelle: leser.GetString(1), Spalte: leser.GetString(2)),
                CancellationToken.None);
            var fremdschluessel = await db.LiesAsync(fremdschluesselSql, [],
                leser => (Kind: leser.GetInt32(0), Eltern: leser.GetInt32(1)), CancellationToken.None);
            var wurzeln = spalten.Where(zeile => zeile.Tabelle is "dbo.Board" or "dbo.Spalte"
                || zeile.Spalte.EndsWith("BoardId", StringComparison.Ordinal));
            var tabellenIds = FindeBoardtabellen(wurzeln.Select(zeile => zeile.Id), fremdschluessel);
            var boardspalten = spalten.Where(zeile => tabellenIds.Contains(zeile.Id));
            return boardspalten.Select(zeile => (zeile.Tabelle, zeile.Spalte)).ToArray();
        });
    }

    private static HashSet<int> FindeBoardtabellen(IEnumerable<int> wurzeln, IEnumerable<(int Kind, int Eltern)> fremdschluessel)
    {
        var gefunden = wurzeln.ToHashSet();
        var kinderJeTabelle = fremdschluessel.ToLookup(schluessel => schluessel.Eltern, schluessel => schluessel.Kind);
        var zuBesuchen = new Queue<int>(gefunden);
        while (zuBesuchen.TryDequeue(out var tabelle))
        {
            foreach (var kind in kinderJeTabelle[tabelle])
            {
                var istNeu = gefunden.Add(kind);
                if (istNeu)
                {
                    zuBesuchen.Enqueue(kind);
                }
            }
        }

        return gefunden;
    }
}
