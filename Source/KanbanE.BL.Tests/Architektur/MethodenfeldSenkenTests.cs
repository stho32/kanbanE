using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public sealed partial class MethodenfeldSenkenTests
{
    // api.endpunkt schreibt Methoden aus den Metadaten der Endpunkte: der Server legt sie fest, kein Aufrufer.
    private const string ServerseitigeZeile = "api.endpunkt";

    [Test]
    public void R73_keine_protokollzeile_gibt_die_methode_der_anfrage_unmittelbar_weiter()
    {
        var stellen = FindeMethodenzeilen();

        Assert.That(stellen.Select(stelle => stelle.Ereignis), Is.SupersetOf(new[]
        {
            "anfrage.beantwortet", "anfrage.langsam", "anfrage.abgewiesen", "anfrage.fehlgeschlagen", "herkunft.abgewiesen"
        }), "Positivkontrolle: die Abtastung findet die Stellen");
        foreach (var stelle in stellen)
        {
            Assert.That(stelle.Aufruf, Does.Contain("Methodenfeld.Standard("), $"{stelle.Ort}: {stelle.Ereignis}");
            var ohneAbbildung = AbbildungAufruf().Replace(stelle.Aufruf, "");
            Assert.That(ohneAbbildung, Does.Not.Match(@"\.Method\b"), $"{stelle.Ort}: {stelle.Ereignis} reicht die Methode der Anfrage unmittelbar weiter");
        }
    }

    private static List<(string Ort, string Ereignis, string Aufruf)> FindeMethodenzeilen()
    {
        var web = Path.Combine(Quelltext.Finde().Wurzel.FullName, "KanbanE.Web");
        var funde = new List<(string, string, string)>();
        var dateien = Directory.EnumerateFiles(web, "*.cs", SearchOption.AllDirectories)
            .Where(pfad => !pfad.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
        foreach (var datei in dateien)
        {
            var text = File.ReadAllText(datei);
            foreach (Match treffer in MethodeInVorlage().Matches(text))
            {
                var ereignis = treffer.Groups["ereignis"].Value;
                if (ereignis == ServerseitigeZeile)
                {
                    continue;
                }

                var ende = text.IndexOf(';', treffer.Index);
                funde.Add((Path.GetRelativePath(web, datei), ereignis, text[treffer.Index..ende]));
            }
        }

        return funde;
    }

    [GeneratedRegex(@"""(?<ereignis>[a-z]+\.[a-z]+)[^""]*\bmethode=\{Methode\}", RegexOptions.CultureInvariant)]
    private static partial Regex MethodeInVorlage();

    [GeneratedRegex(@"Methodenfeld\.Standard\([^()]*(?:\([^()]*\)[^()]*)*\)", RegexOptions.CultureInvariant)]
    private static partial Regex AbbildungAufruf();
}
