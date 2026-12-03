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
        Assert.That(loeschstellen, Is.Empty);
    }

    [GeneratedRegex(@"\b(?:DELETE\s+(?:FROM\s+)?|TRUNCATE\s+TABLE\s+|MERGE\s+(?:INTO\s+)?)(?:dbo\s*\.\s*)?\[?AufgabeKommentar\b", RegexOptions.IgnoreCase)]
    private static partial Regex Loeschstelle();
}
