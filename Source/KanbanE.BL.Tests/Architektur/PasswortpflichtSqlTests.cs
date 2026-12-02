using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// F2 der Angriffsmatrix I0017: die Passwortpflicht wird nur im Anlegen und im Neusetzen (R00036) gesetzt und nur im Wechsel
// unter der Pflicht zurückgesetzt; keine andere SQL-Anweisung der Produktion schreibt die Spalte (Abtastung aller const-SQL-Texte).
[TestFixture]
public class PasswortpflichtSqlTests
{
    private const string Spalte = "MussPasswortAendern";

    [Test]
    public void Wenn_alle_sql_texte_abgetastet_werden_dann_schreiben_nur_anlegen_neusetzen_und_pflichtwechsel_die_passwortpflicht()
    {
        var schreibend = SqlTexte().Where(text => text.Sql.Contains(Spalte, StringComparison.Ordinal) && IstSchreibend(text.Sql))
            .ToDictionary(text => text.Name, text => GeschriebenerWert(text.Sql));

        Assert.That(schreibend, Is.EquivalentTo(new Dictionary<string, string>
        {
            ["LegeSuperadminAn"] = "0",
            ["LegeBenutzerAn"] = "1",
            ["SetzePasswortUndPflicht"] = "1",
            ["ErsetzeVergebenesWennUnveraendert"] = "0"
        }));
        Assert.That(SqlTexte().Count(text => text.Sql.Contains(Spalte, StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(4),
            "Positivkontrolle: auch lesende Texte mit der Spalte wurden gefunden");
    }

    // Das Neusetzen setzt die Pflicht nur zusammen mit dem Löschen aller Sitzungen des Benutzers (ADR-0045, Invariante der Sitzungsauflösung).
    [Test]
    public void Wenn_das_neusetzen_die_pflicht_setzt_dann_loescht_dieselbe_datei_alle_sitzungen_des_benutzers()
    {
        var neusetzen = SqlTexte().Where(text => text.Name == "SetzePasswortUndPflicht").ToList();
        var loeschen = SqlTexte().Where(text => text.Name == "BeendeSitzungenDesBenutzers").ToList();

        Assert.That(neusetzen, Has.Count.EqualTo(1), "Positivkontrolle: die Abtastung findet das Neusetzen");
        Assert.That(loeschen, Has.Count.EqualTo(1));
        Assert.That(Path.GetDirectoryName(neusetzen[0].Datei), Is.EqualTo(Path.GetDirectoryName(loeschen[0].Datei)), "beide im BenutzerRepository");
        Assert.That(Regex.Replace(loeschen[0].Sql, "\\s+", " ").Trim().TrimEnd(';'), Is.EqualTo("DELETE FROM dbo.Sitzung WHERE BenutzerId = @Id"));
        Assert.That(File.ReadAllText(neusetzen[0].Datei), Does.Contain("await BeendeAlleSitzungenAsync(transaktion, setzung.BenutzerId, ct)"));
    }

    private static IEnumerable<(string Name, string Sql, string Datei)> SqlTexte()
    {
        var quelltext = Quelltext.Finde();
        foreach (var projekt in new[] { "KanbanE.BL", "KanbanE.Web" })
        {
            var ordner = Path.Combine(quelltext.Wurzel.FullName, projekt);
            foreach (var datei in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories)
                .Where(datei => !datei.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                var inhalt = File.ReadAllText(datei);
                foreach (Match treffer in Regex.Matches(inhalt, "const string (\\w+) = \"\"\"(.*?)\"\"\"", RegexOptions.Singleline))
                {
                    yield return (treffer.Groups[1].Value, treffer.Groups[2].Value, datei);
                }
            }
        }
    }

    private static bool IstSchreibend(string sql) =>
        Regex.IsMatch(sql, "\\b(INSERT|UPDATE|MERGE)\\b", RegexOptions.IgnoreCase);

    private static string GeschriebenerWert(string sql)
    {
        var gesetzt = Regex.Match(sql, $"\\b{Spalte}\\s*=\\s*([^\\s,]+)");
        if (gesetzt.Success)
        {
            return gesetzt.Groups[1].Value;
        }

        var einfuegen = Regex.Match(sql, "\\(([^)]*\\b" + Spalte + "\\b[^)]*)\\)\\s*(?:OUTPUT[^\\n]*\\s*)?VALUES\\s*\\(([^)]*)\\)", RegexOptions.Singleline);
        if (!einfuegen.Success)
        {
            return "?";
        }

        var spalten = einfuegen.Groups[1].Value.Split(',').Select(spalte => spalte.Trim()).ToList();
        var werte = einfuegen.Groups[2].Value.Split(',').Select(wert => wert.Trim()).ToList();
        return werte[spalten.IndexOf(Spalte)];
    }
}
