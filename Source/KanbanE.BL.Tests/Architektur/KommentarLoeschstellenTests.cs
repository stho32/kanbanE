using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// Angriffsmatrix I0105 U3: die Datenbank ließe DELETE und TRUNCATE auf dbo.AufgabeKommentar zu (kein Trigger bis I0112) — darum hält
// dieser Test fest, dass kein SQL-Text der Anwendung Kommentare löscht, leert oder per MERGE ändert.
[TestFixture]
public sealed partial class KommentarLoeschstellenTests
{
    [Test]
    public void U3_Wenn_alle_Quelltexte_und_Migrationen_abgetastet_werden_dann_loescht_keine_Stelle_einen_Kommentar()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        var dateien = new[] { "KanbanE.BL", "KanbanE.Web" }
            .SelectMany(projekt => Directory.EnumerateFiles(Path.Combine(wurzel, projekt), "*.*", SearchOption.AllDirectories))
            .Where(pfad => pfad.EndsWith(".cs", StringComparison.Ordinal) || pfad.EndsWith(".sql", StringComparison.Ordinal))
            .Where(pfad => !pfad.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !pfad.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();

        var loeschstellen = dateien.Where(pfad => Loeschstelle().IsMatch(File.ReadAllText(pfad))).Select(Path.GetFileName).ToList();

        Assert.That(dateien, Has.Some.EndsWith("0022_aufgabe_kommentar.sql"), "Positivkontrolle: die Migration der Kommentare wird abgetastet");
        Assert.That(Loeschstelle().IsMatch("DELETE FROM dbo.AufgabeKommentar WHERE Id = @Id;"), Is.True, "Positivkontrolle: das Muster erkennt ein Löschen");
        Assert.That(Loeschstelle().IsMatch("TRUNCATE TABLE dbo.AufgabeKommentar;"), Is.True);
        foreach (var verdeckt in new[]
        {
            "DELETE k FROM dbo.AufgabeKommentar k WHERE k.Id = 1;", "DELETE TOP (10) FROM dbo.AufgabeKommentar;", "DELETE TOP (10) k FROM [dbo].[AufgabeKommentar] k;",
            "DELETE FROM [dbo].[AufgabeKommentar];", "DELETE k\n  FROM dbo.AufgabeKommentar AS k;", "MERGE INTO [dbo].[AufgabeKommentar] AS z USING q ON 1 = 0 WHEN MATCHED THEN DELETE;"
        })
        {
            Assert.That(Loeschstelle().IsMatch(verdeckt), Is.True, $"Positivkontrolle: das Muster erkennt auch {verdeckt}");
        }

        Assert.That(Loeschstelle().IsMatch("SELECT k.Id FROM dbo.AufgabeKommentar k WHERE k.Id = 1;"), Is.False, "Negativkontrolle: Lesen ist kein Löschen");
        Assert.That(loeschstellen, Is.Empty);
    }

    // DELETE [TOP (n)] [Alias | FROM] … bis zur Tabelle (auch mit Alias hinter DELETE und eckig geklammerten Namen), TRUNCATE TABLE und MERGE.
    [GeneratedRegex(@"\b(?:DELETE\s+(?:TOP\s*\(\s*\w+\s*\)\s*(?:PERCENT\s+)?)?(?:\[?\w+\]?\s+)?(?:FROM\s+)?|TRUNCATE\s+TABLE\s+|MERGE\s+(?:INTO\s+)?)(?:\[?dbo\]?\s*\.\s*)?\[?AufgabeKommentar\b|\bDELETE\b[^;]*?\bFROM\s+(?:\[?dbo\]?\s*\.\s*)?\[?AufgabeKommentar\b", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Loeschstelle();
}
