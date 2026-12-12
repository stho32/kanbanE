using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// ADR-0082 „Durchsetzung (a)“, Pre-Mortem „fünfter Leser“ (I0077): wer die Klassen eines Boards liest, geht durch den einen Baustein `WirksameKlassen`. `dbo.Klassenvorgabe` und
// `dbo.BoardKlasse` stehen in SQL nur im Topic Klassenvorgabe und in der Tabelle der Boardteile; außerhalb des Bausteins liest nur, wer hier mit Grund steht.
[TestFixture]
public class KlassenleserSqlTests
{
    private const string Baustein = "Klassenvorgabe/Boardklassen/WirksameKlassen.cs";
    private const string Boardteile = "Boardkopie/Boardteile.cs";

    private static readonly Dictionary<string, string> LeserAusserhalbDesBausteins = new()
    {
        ["Klassenvorgabe/KlassenRepository.cs"] = "pflegt und liest die Vorgabe selbst (Instanzliste), keine Klassen eines Boards",
        ["Boardklassen/BoardKlassenRepository.cs"] = "Schreibweg: kopiert die Vorgabe beim Wechsel zu „eigene“ und beim Duplizieren die Wahl und Zeilen der Vorlage, nie die wirksame Liste"
    };

    [Test]
    public void Wenn_alle_Quelltexte_abgetastet_werden_dann_stehen_Klassenvorgabe_und_BoardKlasse_nur_im_Topic_oder_in_den_Boardteilen_und_Leser_nur_im_Baustein()
    {
        var treffer = Fundstellen().ToList();

        var ausserhalbDesTopics = treffer.Where(t => !t.Datei.StartsWith("Klassenvorgabe/", StringComparison.Ordinal) && !t.Datei.StartsWith("Boardklassen/", StringComparison.Ordinal) && t.Datei != Boardteile).Select(t => t.Datei).Distinct();
        var fremdeLeser = treffer.Where(t => t.Liest && t.Datei != Baustein && t.Datei != Boardteile && !LeserAusserhalbDesBausteins.ContainsKey(t.Datei)).Select(t => t.Datei).Distinct();
        var verwaiste = LeserAusserhalbDesBausteins.Keys.Except(treffer.Where(t => t.Liest).Select(t => t.Datei));

        Assert.That(ausserhalbDesTopics, Is.Empty, "SQL über dbo.Klassenvorgabe oder dbo.BoardKlasse außerhalb der Topics Klassenvorgabe und Boardklassen");
        Assert.That(fremdeLeser, Is.Empty, "ein weiterer Leser der Klassen neben dem Baustein und ohne Grund auf der Liste");
        Assert.That(verwaiste, Is.Empty, "Ausnahme ohne Fundstelle");
        Assert.That(treffer.Any(t => t.Datei == Baustein && t.Liest), Is.True, "Positivkontrolle: der Baustein selbst wird gefunden");
    }

    [TestCase("SELECT * FROM dbo.Klassenvorgabe v;", true)]
    [TestCase("SELECT * FROM dbo.Klassenvorgabe WITH (UPDLOCK) WHERE 1 = 1;", true)]
    [TestCase("  JOIN dbo.BoardKlasse bk ON bk.BoardId = b.Id", true)]
    [TestCase("INSERT INTO dbo.BoardKlasse (BoardId) VALUES (1);", false)]
    [TestCase("DELETE dbo.BoardKlasse WHERE BoardId = 1;", false)]
    [TestCase("SELECT 1 FROM dbo.BoardKlassenwahl w;", false)]
    public void Wenn_die_Abtastung_einen_Text_sieht_dann_zaehlt_sie_FROM_und_JOIN_als_Lesen_und_nicht_die_Wahltabelle(string sql, bool liest)
    {
        Assert.That(Liest(sql), Is.EqualTo(liest));
    }

    private static bool Liest(string text) => Regex.IsMatch(text, @"\b(?:FROM|JOIN)\s+dbo\.(?:Klassenvorgabe|BoardKlasse)\b", RegexOptions.IgnoreCase);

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
                var nenntTabelle = Regex.IsMatch(ohneKommentare, @"\bdbo\.(?:Klassenvorgabe|BoardKlasse)\b");
                if (nenntTabelle)
                {
                    var relativ = Path.GetRelativePath(ordner, datei).Replace(Path.DirectorySeparatorChar, '/');
                    yield return (relativ, Liest(ohneKommentare));
                }
            }
        }
    }
}
