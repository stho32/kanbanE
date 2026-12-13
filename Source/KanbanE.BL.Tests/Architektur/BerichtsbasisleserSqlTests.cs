using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// ADR-0085 Entscheidung 4, Angriffsmatrix I0080 F6: wer wissen will, ab wann ein Bericht rechnet und welche Spalte als erledigt zählt, geht durch die eine Lesestelle `Boardberichtsbasis`.
// `dbo.BoardBerichtsbasis` steht in SQL nur im Topic Berichtsbasis, im Register der Spaltenverweise (Zählung beim Entfernen) und in der Tabelle der Boardteile.
[TestFixture]
public class BerichtsbasisleserSqlTests
{
    private const string Lesestelle = "Boards/Berichtsbasis/Boardberichtsbasis.cs";

    private static readonly Dictionary<string, string> AusserhalbDesTopics = new()
    {
        ["Boards/Spalten/Spaltenverweise.cs"] = "zählt beim Entfernen einer Spalte nur, ob „Erledigt heißt“ auf sie zeigt, und liest keinen Wert der Einstellung",
        ["Boardkopie/Boardteile.cs"] = "benennt die Tabelle als kopierten Boardteil, ohne sie zu lesen"
    };

    [Test]
    public void Wenn_alle_Quelltexte_abgetastet_werden_dann_steht_dbo_BoardBerichtsbasis_nur_im_Topic_oder_mit_Grund_und_gelesen_wird_nur_in_der_Lesestelle()
    {
        var treffer = Fundstellen().ToList();

        var fremde = treffer.Where(t => !t.Datei.StartsWith("Boards/Berichtsbasis/", StringComparison.Ordinal) && !AusserhalbDesTopics.ContainsKey(t.Datei)).Select(t => t.Datei).Distinct();
        var fremdeLeser = treffer.Where(t => t.Liest && t.Datei != Lesestelle && t.Datei != "Boards/Berichtsbasis/BoardBerichtsbasisRepository.cs"
            && t.Datei != "Boards/Spalten/Spaltenverweise.cs").Select(t => t.Datei).Distinct();
        var verwaiste = AusserhalbDesTopics.Keys.Except(treffer.Select(t => t.Datei));

        Assert.That(fremde, Is.Empty, "SQL über dbo.BoardBerichtsbasis außerhalb des Topics Berichtsbasis und ohne Grund auf der Liste");
        Assert.That(fremdeLeser, Is.Empty, "ein weiterer Leser neben der Lesestelle");
        Assert.That(verwaiste, Is.Empty, "Ausnahme ohne Fundstelle");
        Assert.That(treffer.Any(t => t.Datei == Lesestelle && t.Liest), Is.True, "Positivkontrolle: die Lesestelle selbst wird gefunden");
    }

    [TestCase("SELECT * FROM dbo.BoardBerichtsbasis b;", true)]
    [TestCase("  LEFT JOIN dbo.BoardBerichtsbasis bb ON bb.BoardId = b.Id", true)]
    [TestCase("INSERT INTO dbo.BoardBerichtsbasis (BoardId) VALUES (1);", false)]
    [TestCase("UPDATE dbo.BoardBerichtsbasis SET RechnenAb = NULL;", false)]
    public void Wenn_die_Abtastung_einen_Text_sieht_dann_zaehlt_sie_FROM_und_JOIN_als_Lesen(string sql, bool liest)
    {
        Assert.That(Liest(sql), Is.EqualTo(liest));
    }

    private static bool Liest(string text) => Regex.IsMatch(text, @"\b(?:FROM|JOIN)\s+dbo\.BoardBerichtsbasis\b", RegexOptions.IgnoreCase);

    private static IEnumerable<(string Datei, bool Liest)> Fundstellen()
    {
        var quelltext = Quelltext.Finde();
        foreach (var projekt in new[] { "KanbanE.BL", "KanbanE.Web" })
        {
            var ordner = Path.Combine(quelltext.Wurzel.FullName, projekt);
            foreach (var datei in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories)
                .Where(d => !d.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                         && !d.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                var ohneKommentare = Regex.Replace(File.ReadAllText(datei), @"//[^\n]*", " ");
                if (Regex.IsMatch(ohneKommentare, @"\bdbo\.BoardBerichtsbasis\b"))
                {
                    var relativ = Path.GetRelativePath(ordner, datei).Replace(Path.DirectorySeparatorChar, '/');
                    yield return (relativ, Liest(ohneKommentare));
                }
            }
        }
    }
}
