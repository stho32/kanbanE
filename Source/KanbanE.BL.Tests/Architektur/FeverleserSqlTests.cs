using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// ADR-0086 Entscheidung 4, Angriffsmatrix I0081 E7: wer wissen will, womit das Fever-Chart eines Boards rechnet, geht durch die eine Lesestelle `Boardfever`.
// `dbo.BoardFever` steht in SQL nur im Topic Fever und in der Tabelle der Boardteile.
[TestFixture]
public class FeverleserSqlTests
{
    private const string Lesestelle = "Boards/Fever/Boardfever.cs";

    private static readonly Dictionary<string, string> AusserhalbDesTopics = new()
    {
        ["Boardkopie/Boardteile.cs"] = "benennt die Tabelle als kopierten Boardteil, ohne sie zu lesen"
    };

    [Test]
    public void Wenn_alle_Quelltexte_abgetastet_werden_dann_steht_dbo_BoardBerichtsbasis_nur_im_Topic_oder_mit_Grund_und_gelesen_wird_nur_in_der_Lesestelle()
    {
        var treffer = Fundstellen().ToList();

        var fremde = treffer.Where(t => !t.Datei.StartsWith("Boards/Fever/", StringComparison.Ordinal) && !AusserhalbDesTopics.ContainsKey(t.Datei)).Select(t => t.Datei).Distinct();
        var fremdeLeser = treffer.Where(t => t.Liest && t.Datei != Lesestelle && t.Datei != "Boards/Fever/BoardFeverRepository.cs").Select(t => t.Datei).Distinct();
        var verwaiste = AusserhalbDesTopics.Keys.Except(treffer.Select(t => t.Datei));

        Assert.That(fremde, Is.Empty, "SQL über dbo.BoardFever außerhalb des Topics Berichtsbasis und ohne Grund auf der Liste");
        Assert.That(fremdeLeser, Is.Empty, "ein weiterer Leser neben der Lesestelle");
        Assert.That(verwaiste, Is.Empty, "Ausnahme ohne Fundstelle");
        Assert.That(treffer.Any(t => t.Datei == Lesestelle && t.Liest), Is.True, "Positivkontrolle: die Lesestelle selbst wird gefunden");
    }

    [TestCase("SELECT * FROM dbo.BoardFever b;", true)]
    [TestCase("  LEFT JOIN dbo.BoardFever bb ON bb.BoardId = b.Id", true)]
    [TestCase("INSERT INTO dbo.BoardFever (BoardId) VALUES (1);", false)]
    [TestCase("UPDATE dbo.BoardFever SET Puffer = NULL;", false)]
    public void Wenn_die_Abtastung_einen_Text_sieht_dann_zaehlt_sie_FROM_und_JOIN_als_Lesen(string sql, bool liest)
    {
        Assert.That(Liest(sql), Is.EqualTo(liest));
    }

    private static bool Liest(string text) => Regex.IsMatch(text, @"\b(?:FROM|JOIN)\s+dbo\.BoardFever\b", RegexOptions.IgnoreCase);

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
                if (Regex.IsMatch(ohneKommentare, @"\bdbo\.BoardFever\b"))
                {
                    var relativ = Path.GetRelativePath(ordner, datei).Replace(Path.DirectorySeparatorChar, '/');
                    yield return (relativ, Liest(ohneKommentare));
                }
            }
        }
    }
}
