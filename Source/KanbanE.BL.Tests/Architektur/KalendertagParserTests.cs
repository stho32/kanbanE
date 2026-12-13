using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00131 (Angriffsmatrix I0081 D8): ein Kalendertag aus dem Netz wird an genau zwei Stellen streng gelesen — Kalendertag (Rechnen ab, Zieltermin) und die Fälligkeitsregel der Aufgaben. Wer einen
// dritten Weg mit `DateOnly.Parse` oder `TryParse` (kulturabhängig, Zeitanteile, Kurzformen) baut, fällt hier auf.
[TestFixture]
public class KalendertagParserTests
{
    private static readonly string[] Erlaubt = ["Abfragen/Kalendertag.cs", "Aufgaben/Aendern/Faelligkeitsregel.cs"];

    // Das Termin-Repository wandelt ein bereits von Termineingabepruefung (über Kalendertag) geprüftes Datum in den Spaltenwert; es liest nichts Fremdes.
    private static readonly string[] NurUmwandlung = ["Boards/Termine/BoardTerminRepository.cs"];

    [Test]
    public void Wenn_alle_Quelltexte_abgetastet_werden_dann_liest_nur_Kalendertag_und_die_Faelligkeitsregel_einen_Tag_mit_TryParseExact_und_niemand_mit_DateOnly_Parse()
    {
        var quelltext = Quelltext.Finde();
        var ordner = Path.Combine(quelltext.Wurzel.FullName, "KanbanE.BL");
        var mitExakt = new List<string>();
        var lose = new List<string>();
        foreach (var datei in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories)
            .Where(d => !d.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                     && !d.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
        {
            var text = Regex.Replace(File.ReadAllText(datei), @"//[^\n]*", " ");
            var relativ = Path.GetRelativePath(ordner, datei).Replace(Path.DirectorySeparatorChar, '/');
            if (Regex.IsMatch(text, @"\bDateOnly\.TryParseExact\b"))
            {
                mitExakt.Add(relativ);
            }

            if (Regex.IsMatch(text, @"\bDateOnly\.(?:Parse|TryParse|ParseExact)\b") && !NurUmwandlung.Contains(relativ))
            {
                lose.Add(relativ);
            }
        }

        Assert.That(mitExakt, Is.EquivalentTo(Erlaubt), "DateOnly.TryParseExact nur an den zwei erlaubten Stellen");
        Assert.That(lose, Is.Empty, "kein DateOnly.Parse, TryParse oder ParseExact");
    }
}
