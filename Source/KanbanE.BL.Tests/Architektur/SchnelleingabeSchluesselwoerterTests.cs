using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// I0095 (R00150, Angriffsmatrix X1/X2): die Schlüsselwörter der Schnelleingabe kennt genau ein Baustein; alle anderen Schichten, auch die Oberfläche, zeigen nur, was der Server deutet.
[TestFixture]
public sealed partial class SchnelleingabeSchluesselwoerterTests
{
    private const string Baustein = "KanbanE.BL/Aufgaben/Schnelleingabe/";

    [Test]
    public void Die_Woerter_class_label_und_due_stehen_im_Produktcode_nur_im_Baustein_der_Schnelleingabe()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;

        var funde = Funde(wurzel);

        Assert.That(funde, Is.Empty, "Schlüsselwörter außerhalb des Bausteins: " + string.Join("; ", funde));
    }

    [Test]
    public void Positivkontrolle_das_Muster_erkennt_die_Schluesselwoerter_als_Literal_und_als_Muster()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Schluesselwort().IsMatch("""var s = "class:";"""), Is.True);
            Assert.That(Schluesselwort().IsMatch("""const m = /^label:(.*)/;"""), Is.True);
            Assert.That(Schluesselwort().IsMatch("""text.StartsWith("due:", Ordinal)"""), Is.True);
            Assert.That(Schluesselwort().IsMatch("""var x = "Klasse: Fehler";"""), Is.False, "ein deutsches Beschriftungswort ist kein Schlüsselwort");
            Assert.That(Schluesselwort().IsMatch("""var gruppe = "subclass:";"""), Is.False, "nur das ganze Wort zählt");
        });
    }

    [Test]
    public void Positivkontrolle_eine_Probedatei_ausserhalb_des_Bausteins_macht_den_Test_rot()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        var probe = Path.Combine(wurzel, "KanbanE.Web", "wwwroot", "zz-schluesselwort-probe.js");
        File.WriteAllText(probe, "const k = 'class:';\n");
        try
        {
            Assert.That(Funde(wurzel), Has.Some.Contain("zz-schluesselwort-probe.js"));
        }
        finally
        {
            File.Delete(probe);
        }
    }

    private static List<string> Funde(string wurzel)
    {
        var dateien = new[] { "KanbanE.BL", "KanbanE.Web" }
            .SelectMany(projekt => Directory.EnumerateFiles(Path.Combine(wurzel, projekt), "*.*", SearchOption.AllDirectories))
            // Stylesheets bleiben außen vor: Selektoren wie `label:hover` sind keine Deutung des Titels.
            .Where(pfad => pfad.EndsWith(".cs", StringComparison.Ordinal) || pfad.EndsWith(".js", StringComparison.Ordinal)
                || pfad.EndsWith(".html", StringComparison.Ordinal))
            .Where(pfad => !pfad.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !pfad.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(pfad => !Path.GetRelativePath(wurzel, pfad).Replace('\\', '/').StartsWith(Baustein, StringComparison.Ordinal));
        return dateien
            .SelectMany(pfad => File.ReadLines(pfad)
                .Select((zeile, stelle) => (Pfad: Path.GetRelativePath(wurzel, pfad), Nummer: stelle + 1, Zeile: zeile))
                .Where(eintrag => Schluesselwort().IsMatch(eintrag.Zeile) && !IstKommentar(eintrag.Zeile)))
            .Select(eintrag => $"{eintrag.Pfad}:{eintrag.Nummer}")
            .ToList();
    }

    private static bool IstKommentar(string zeile)
    {
        var rest = zeile.TrimStart();
        return rest.StartsWith("//", StringComparison.Ordinal) || rest.StartsWith('*') || rest.StartsWith("/*", StringComparison.Ordinal);
    }

    // Ein Schlüsselwort mit Doppelpunkt direkt hinter einem Anführungszeichen, Schrägstrich, Klammer oder Wortgrenze; „Klasse:“ als Beschriftung zählt nicht (anderes Wort).
    [GeneratedRegex(@"(?<![\p{L}\p{N}_])(?:class|label|due):", RegexOptions.CultureInvariant)]
    private static partial Regex Schluesselwort();
}
