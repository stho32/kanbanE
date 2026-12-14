using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// B1457 (R00143, ADR-0097 Entscheidung 3 und Pre-Mortem 2; Angriffsmatrix I0035 J3, Mutant M14): Eingang ist die unveränderliche Anlagefolge — den Wert vergibt der
// Standardwert der Spalte beim Einfügen, über jeden Schreibweg. Kein Quelltext des Programms nennt die Spalte in einem INSERT, UPDATE oder MERGE an dbo.Aufgabe;
// nur die Migration, die sie anlegt und den Bestand füllt, darf es. Das Lesen (WHERE, ORDER BY, SELECT) bleibt erlaubt.
[TestFixture]
public sealed class AufgabeEingangTests
{
    private const string Migrationsende = "_aufgabe_eingang.sql";
    private const RegexOptions SqlMuster = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline;
    private const string AufgabeTabelle = @"(?:\[?dbo\]?\s*\.\s*)?\[?Aufgabe\]?(?![\w])";

    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void J3_Kein_Quelltext_des_Programms_ausser_der_Migration_setzt_Eingang_der_Aufgabe()
    {
        var dateien = Directory.EnumerateFiles(_quelle.Wurzel.FullName, "*", SearchOption.AllDirectories)
            .Where(IstSqlQuelleDesProgramms)
            .ToArray();

        var schreiber = dateien.Where(datei => SetztEingang(File.ReadAllText(datei))).Select(datei => Path.GetRelativePath(_quelle.Wurzel.FullName, datei)).ToArray();

        Assert.That(dateien, Is.Not.Empty, "Positivkontrolle: der Test sieht Quelltext");
        Assert.That(schreiber, Is.Empty, "Schreibwege, die Eingang nennen");
    }

    [Test]
    public void J3_Die_Migration_ist_die_einzige_Stelle_die_Eingang_schreibt()
    {
        var migration = Directory.EnumerateFiles(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Migrationen"), "*" + Migrationsende).Single();

        Assert.That(SetztEingang(File.ReadAllText(migration)), Is.True, "die Rückfüllung setzt Eingang (UPDATE) — der Wächter erkennt sie, darum ist sie ausgenommen");
    }

    [TestCase("INSERT INTO dbo.Aufgabe (Id, Titel, Eingang) VALUES (@Id, @Titel, 5);")]
    [TestCase("INSERT dbo.Aufgabe (Eingang, Id) SELECT 1, NEWID();")]
    [TestCase("UPDATE dbo.Aufgabe SET Eingang = Eingang + 1 WHERE Id = @Id;")]
    [TestCase("UPDATE dbo.Aufgabe SET Titel = @Titel, Eingang = @Eingang WHERE Id = @Id;")]
    [TestCase("UPDATE a SET a.[Eingang] = @Eingang FROM dbo.Aufgabe AS a WHERE a.Id = @Id;")]
    [TestCase("MERGE dbo.Aufgabe AS ziel USING (SELECT @Id AS Id) AS quelle ON ziel.Id = quelle.Id WHEN MATCHED THEN UPDATE SET Eingang = 1;")]
    public void J3_Der_Waechter_erkennt_jede_Schreibung_von_Eingang(string sql)
    {
        Assert.That(SetztEingang(sql), Is.True);
    }

    [TestCase("SELECT a.Eingang FROM dbo.Aufgabe a WHERE a.Eingang < @Nach ORDER BY a.Eingang DESC;")]
    [TestCase("UPDATE dbo.Aufgabe SET Titel = @Titel WHERE Eingang < @Nach;")]
    [TestCase("INSERT INTO dbo.Aufgabe (Id, Titel) SELECT NEWID(), N'x' FROM dbo.Aufgabe a WHERE a.Eingang < 5;")]
    [TestCase("UPDATE dbo.Andere SET Eingang = 1;")]
    [TestCase("INSERT INTO dbo.AufgabeLabel (AufgabeId, Eingang) VALUES (@Id, 1);")]
    public void J3_Der_Waechter_laesst_Lesen_und_fremde_Tabellen_zu(string sql)
    {
        Assert.That(SetztEingang(sql), Is.False);
    }

    private static bool IstSqlQuelleDesProgramms(string datei)
    {
        var teilpfade = datei.Split(Path.DirectorySeparatorChar);
        var istProduktiv = !teilpfade.Any(teil => teil is "bin" or "obj" or "KanbanE.BL.Tests" or "KanbanE.BL.IntegrationTests" or "KanbanE.AcceptanceTests" or "node_modules");
        var istDieMigration = datei.EndsWith(Migrationsende, StringComparison.Ordinal);
        var extension = Path.GetExtension(datei);
        return istProduktiv && !istDieMigration && extension is ".sql" or ".cs";
    }

    private static bool SetztEingang(string sql) =>
        NenntEingangImInsert(sql) || NenntEingangImMerge(sql) || AufgabeUpdates(sql).Any(set => Regex.IsMatch(set, @"(?:^|,)\s*(?:\[?\w+\]?\s*\.\s*)?\[?Eingang\]?\s*=", SqlMuster));

    private static bool NenntEingangImInsert(string sql)
    {
        var inserts = Regex.Matches(sql, $@"\bINSERT\s+(?:INTO\s+)?{AufgabeTabelle}\s*\((?<spalten>[^)]*)\)", SqlMuster);
        return inserts.Any(insert => Regex.IsMatch(insert.Groups["spalten"].Value, @"\bEingang\b", SqlMuster));
    }

    private static bool NenntEingangImMerge(string sql) =>
        Regex.IsMatch(sql, $@"\bMERGE\s+(?:INTO\s+)?{AufgabeTabelle}[^;]*?\bEingang\b", SqlMuster);

    private static IEnumerable<string> AufgabeUpdates(string sql)
    {
        var updates = Regex.Matches(sql, @"\bUPDATE\s+(?<ziel>[\w.\[\]]+)\s+SET\s+(?<set>.*?)(?=\bFROM\b|\bWHERE\b|;|$)(?<rest>[^;]*)", SqlMuster);
        foreach (Match update in updates)
        {
            var ziel = update.Groups["ziel"].Value;
            var istAufgabeTabelle = Regex.IsMatch(ziel, $"^{AufgabeTabelle}$", SqlMuster);
            var alias = Regex.Escape(ziel.Trim('[', ']'));
            var istAufgabeAlias = Regex.IsMatch(update.Groups["rest"].Value, $@"\bFROM\s+{AufgabeTabelle}\s+(?:AS\s+)?\[?{alias}\]?(?!\w)", SqlMuster);
            if (istAufgabeTabelle || istAufgabeAlias)
            {
                yield return update.Groups["set"].Value;
            }
        }
    }
}
