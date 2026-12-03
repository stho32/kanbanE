using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// Angriffsmatrix I0201 F11, Allquantor über den Code: jeder SQL-Schreibweg auf dbo.Anwendung ist bekannt. Ein neuer Weg, der ein Kürzel
// einfügt oder ändert, macht diesen Test rot, bis er seine Zeile in der Matrix und seinen Test gegen die Registerregel der Datenbank hat.
[TestFixture]
public sealed partial class AnwendungskuerzelSchreibwegeTests
{
    [Test]
    public void F11_Wenn_der_Code_Anwendungen_schreibt_dann_kennt_der_Test_jeden_Weg_der_ein_Kuerzel_setzt()
    {
        var wurzel = Path.GetFullPath(Path.Combine(Quelle(), "..", ".."));
        var dateien = new[] { "KanbanE.BL", "KanbanE.Web" }
            .SelectMany(projekt => Directory.EnumerateFiles(Path.Combine(wurzel, projekt), "*.cs", SearchOption.AllDirectories))
            .Where(datei => !datei.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToArray();
        Assert.That(dateien, Is.Not.Empty, "Positivkontrolle: der Quelltext liegt vor");

        var einfuegen = new List<string>();
        var kuerzelSetzen = new List<string>();
        var nurAndereSpalten = new List<string>();
        foreach (var datei in dateien)
        {
            var text = File.ReadAllText(datei);
            var name = Path.GetFileName(datei);
            if (Einfuegen().IsMatch(text))
            {
                einfuegen.Add(name);
            }

            foreach (Match aenderung in Aendern().Matches(text))
            {
                var setzt = SetztKuerzel().IsMatch(aenderung.Groups["set"].Value);
                (setzt ? kuerzelSetzen : nurAndereSpalten).Add(name);
            }
        }

        Assert.That(einfuegen, Is.EqualTo(new[] { "AnwendungRepository.cs" }), "einziger INSERT: das Anlegen");
        Assert.That(kuerzelSetzen, Is.EqualTo(new[] { "AnwendungskuerzelRepository.cs" }), "einziger UPDATE des Kürzels: der Wechsel");
        Assert.That(nurAndereSpalten, Is.EqualTo(new[] { "AnwendungRepository.cs" }), "Name und Repository-Text ändern kein Kürzel");
    }

    private static string Quelle([CallerFilePath] string pfad = "") => Path.GetDirectoryName(pfad)!;

    [GeneratedRegex(@"INSERT\s+INTO\s+dbo\.Anwendung\b(?!\w)", RegexOptions.IgnoreCase)]
    private static partial Regex Einfuegen();

    [GeneratedRegex(@"UPDATE\s+dbo\.Anwendung\b(?!\w)\s+SET\s+(?<set>.*?)\s+WHERE", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Aendern();

    [GeneratedRegex(@"(^|[\s,])Kuerzel\s*=", RegexOptions.IgnoreCase)]
    private static partial Regex SetztKuerzel();
}
