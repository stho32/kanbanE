using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

public sealed class DatenbankpoolTests
{
    [TestCase("KanbanE.AcceptanceTests", "Testumgebung/Testdatenbank.cs")]
    [TestCase("KanbanE.BL.IntegrationTests", "Testhilfen/Testdatenbank.cs")]
    public void R8a_Vor_jedem_SingleUser_wird_der_eigene_Pool_geleert(string projekt, string testdatenbank)
    {
        const string singleUser = @"\bSET\s+SINGLE_USER\b";
        var quelle = Quelltext.Finde();
        var dateien = quelle.QuelldateienMit(projekt, text => Regex.IsMatch(text, singleUser, RegexOptions.IgnoreCase));
        Assert.That(dateien, Does.Contain(testdatenbank), $"R8a {projekt}/{testdatenbank}: Löschweg fehlt.");

        var verstoesse = new List<string>();
        foreach (var datei in dateien)
        {
            var text = File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, projekt, datei));
            if (!PoolVorJedemSingleUser(text, singleUser))
            {
                verstoesse.Add($"{projekt}/{datei}");
            }
        }

        Assert.That(verstoesse, Is.Empty, "R8a: SqlConnection.ClearPool für die eigene Datenbank muss vor SET SINGLE_USER stehen.");
    }

    private static bool PoolVorJedemSingleUser(string text, string singleUser)
    {
        const string eigenerPool =
            @"(?<pool>\w+)\s*=\s*new\s+SqlConnection\s*\(\s*Verbindungszeichenfolge\s*\)\s*;\s*" +
            @"SqlConnection\.ClearPool\s*\(\s*\k<pool>\s*\)";
        var ohneKommentare = Regex.Replace(text, @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
        var abschnitte = Regex.Split(ohneKommentare, singleUser, RegexOptions.IgnoreCase);
        return abschnitte.SkipLast(1).All(abschnitt => Regex.IsMatch(abschnitt, eigenerPool));
    }
}
