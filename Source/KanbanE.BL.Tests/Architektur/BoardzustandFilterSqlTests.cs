using System.Text.RegularExpressions;
using KanbanE.BL.Boards;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public sealed class BoardzustandFilterSqlTests
{
    private static readonly Dictionary<string, string> Ausnahmen = new()
    {
        ["BoardRepository.cs/SperreArchivzustand"] = "Die Zustandsänderung braucht die Boardzeile auch im archivierten Zustand; Zugriffsprüfung unter der Sperre.",
        ["BoardRepository.cs/sql/Slugaufloesung"] = "Die innere Abfrage liefert nur den Schlüssel für die gefilterte und gesperrte äußere Lesung.",
        ["VerwaisteBoardsRepository.cs/LiesNochVerwaiste"] = "Der Superadmin muss auch verwaiste archivierte Boards wieder einem Administrator zuordnen können.",
        ["RechteRepository.cs/LiesBoardsOhneAdministrator"] = "Beim Löschen eines Benutzers dürfen auch archivierte Boards nicht unbemerkt verwaisen.",
        ["RechteRepository.cs/SperreBoardsMitRechtDesBenutzers"] = "Der Rechteentzug beim Löschen eines Benutzers erfasst auch archivierte Boards.",
        ["NummernkreiszuordnungRepository.cs/LiesBoardseiteJeKreis"] = "Instanzverwaltung: Alle Zuordnungen eines Nummernkreises bleiben sichtbar.",
        ["NummernkreiszuordnungRepository.cs/LiesGlobaleKreiseMitBoardzahl"] = "Instanzverwaltung: Ein verwendeter Nummernkreis darf nicht leer erscheinen."
    };

    private static readonly Regex SqlLiteral = new("(?:(?<name>\\w+)\\s*=\\s*)?\\$*\"\"\"(?<sql>.*?)\"\"\"|(?<sql>\"(?:[^\"\\\\\\r\\n]|\\\\.)*\")", RegexOptions.Singleline);
    private static readonly Regex Boardlesung = new(
        @"\b(?:FROM|JOIN)\s+(?:\[dbo\]|dbo)\s*\.\s*(?:\[Board\]|Board\b)(?:\s+(?:AS\s+)?\[?(?<alias>\w+)\]?)?",
        RegexOptions.IgnoreCase);
    private static readonly Regex Filter = new("\\b(?:WHERE|AND)\\s+\\{\\{Boardzustand\\.(?:Aktiv|Archiviert)\\(\"(?<alias>[A-Za-z][A-Za-z0-9]*)\"\\)\\}\\}");
    private static readonly HashSet<string> SqlWoerter = new(StringComparer.OrdinalIgnoreCase)
    {
        "AS", "WITH", "WHERE", "INNER", "LEFT", "RIGHT", "FULL", "CROSS", "JOIN", "ON", "GROUP", "ORDER", "UNION", "OFFSET", "EXCEPT", "INTERSECT"
    };

    [Test]
    public void Wenn_Produktionscode_Boards_liest_dann_sind_alle_Lesungen_gefiltert_oder_begruendet()
    {
        var quelltext = Quelltext.Finde();
        var lesungen = new[] { "KanbanE.BL", "KanbanE.Web" }.SelectMany(projekt => LiesProjekt(quelltext, projekt)).ToArray();
        var ausgenommeneSchluessel = lesungen.Where(lesung => !lesung.IstGefiltert).Select(lesung => lesung.Schluessel).ToArray();
        var befunde = lesungen.Where(lesung => !lesung.IstGefiltert && !HatAusnahme(lesung.Schluessel));

        Assert.Multiple(() =>
        {
            Assert.That(befunde.Select(lesung => $"{lesung.Datei}/{lesung.Schluessel}: {lesung.Sql}"), Is.Empty);
            Assert.That(Ausnahmen.Keys.Except(ausgenommeneSchluessel), Is.Empty, "Ausnahme ohne ungefilterte Lesung");
            Assert.That(lesungen, Has.Length.GreaterThanOrEqualTo(17), "Positivkontrolle für das vollständige Inventar");
            Assert.That(lesungen.Count(lesung => lesung.IstGefiltert), Is.GreaterThanOrEqualTo(15), "Positivkontrolle: die Lesungen mit Boardzustand, nicht nur die Ausnahmen");
        });
    }

    [TestCase("WHERE b.Id = @Id", false)]
    [TestCase("WHERE b.Id = @Id -- AND {{Boardzustand.Aktiv(\"b\")}}", false)]
    [TestCase("WHERE b.Id = @Id /* AND {{Boardzustand.Aktiv(\"b\")}} */", false)]
    [TestCase("WHERE CASE WHEN 1 = 1 AND {{Boardzustand.Aktiv(\"b\")}} THEN 1 ELSE 0 END = 1", false)]
    [TestCase("WHERE b.Id = @Id AND {{Boardzustand.Aktiv(\"x\")}}", false)]
    [TestCase("WHERE b.Id = @Id OR {{Boardzustand.Aktiv(\"b\")}}", false)]
    [TestCase("WHERE {{Boardzustand.Aktiv(\"b\")}} OR b.Id = @Id", false)]
    [TestCase("WHERE {{Boardzustand.Aktiv(\"b\")}} AND (b.Id = @Id OR b.Id = @AndereId)", true)]
    [TestCase("WHERE {{Boardzustand.Archiviert(\"b\")}}", true)]
    public void Wenn_ein_Boardfilter_nicht_die_Boardlesung_einschraenkt_dann_gilt_er_nicht(string bedingung, bool erwartet)
    {
        var lesung = LiesSql("Probe.cs", "Probe", $"SELECT b.Id FROM dbo.Board b {bedingung};").Single();

        Assert.That(lesung.IstGefiltert, Is.EqualTo(erwartet));
        Assert.That(HatAusnahme(lesung.Schluessel), Is.False);
    }

    [TestCase("b")]
    [TestCase("board2")]
    public void Wenn_ein_gueltiger_Alias_eingegeben_wird_dann_schliessen_beide_Boardzustaende_Geloeschte_aus(string alias)
    {
        Assert.That(Boardzustand.Aktiv(alias), Is.EqualTo($"{alias}.GeloeschtAm IS NULL AND {alias}.ArchiviertAm IS NULL"));
        Assert.That(Boardzustand.Archiviert(alias), Is.EqualTo($"{alias}.GeloeschtAm IS NULL AND {alias}.ArchiviertAm IS NOT NULL"));
    }

    [TestCase("")]
    [TestCase("1b")]
    [TestCase("bAlias_2")]
    [TestCase("b b")]
    public void Wenn_der_Boardalias_ungueltig_ist_dann_wird_kein_Praedikat_gebaut(string alias)
    {
        Assert.Throws<ArgumentException>(() => Boardzustand.Aktiv(alias));
        Assert.Throws<ArgumentException>(() => Boardzustand.Archiviert(alias));
    }

    private static IEnumerable<Lesung> LiesProjekt(Quelltext quelltext, string projekt)
    {
        foreach (var pfad in quelltext.QuelldateienMit(projekt, Boardlesung.IsMatch))
        {
            var datei = Path.Combine(quelltext.Wurzel.FullName, projekt, pfad);
            foreach (Match literal in SqlLiteral.Matches(File.ReadAllText(datei)))
            {
                foreach (var lesung in LiesSql(pfad, literal.Groups["name"].Value, literal.Groups["sql"].Value))
                {
                    yield return lesung;
                }
            }
        }
    }

    private static IEnumerable<Lesung> LiesSql(string datei, string name, string sql)
    {
        var code = Regex.Replace(sql, @"--[^\n]*|/\*[\s\S]*?\*/|'(?:[^']|'')*'", " ");
        foreach (var anweisung in code.Split(';'))
        {
            foreach (Match board in Boardlesung.Matches(anweisung))
            {
                var gelesenerAlias = board.Groups["alias"].Value;
                var schluessel = $"{Path.GetFileName(datei)}/{name}";
                var istSlugaufloesung = schluessel == "BoardRepository.cs/sql" && gelesenerAlias.Equals("WHERE", StringComparison.OrdinalIgnoreCase);
                if (istSlugaufloesung)
                {
                    schluessel += "/Slugaufloesung";
                }

                var alias = gelesenerAlias;
                var istOhneAlias = alias.Length == 0 || SqlWoerter.Contains(alias);
                if (istOhneAlias)
                {
                    alias = "Board";
                }

                yield return new Lesung(datei, schluessel, sql, HatFilter(anweisung, board.Index, alias));
            }
        }
    }

    private static bool HatFilter(string anweisung, int position, string alias)
    {
        var zweig = LiesAbfragezweig(anweisung, position);
        zweig = Regex.Replace(zweig, @"\bCASE\b[\s\S]*?\bEND\b", " ", RegexOptions.IgnoreCase);
        zweig = Filter.Replace(zweig, treffer => $" BoardzustandFilter_{treffer.Groups["alias"].Value} ");
        var flach = zweig;
        const string klammerpaar = @"\([^()]*\)";
        while (Regex.IsMatch(flach, klammerpaar))
        {
            flach = Regex.Replace(flach, klammerpaar, " ");
        }

        var enthaeltAlternativen = Regex.IsMatch(flach, @"\b(?:OR|UNION|INTERSECT|EXCEPT)\b", RegexOptions.IgnoreCase);
        return !enthaeltAlternativen && Regex.IsMatch(flach, $@"\bBoardzustandFilter_{Regex.Escape(alias)}\b");
    }

    private static string LiesAbfragezweig(string anweisung, int position)
    {
        var klammern = new Stack<int>();
        for (var index = 0; index < position; index++)
        {
            if (anweisung[index] == '(') klammern.Push(index);
            if (anweisung[index] == ')') klammern.Pop();
        }

        if (klammern.Count == 0) return anweisung;
        var start = klammern.Peek() + 1;
        var tiefe = klammern.Count;
        for (var index = position; index < anweisung.Length; index++)
        {
            if (anweisung[index] == '(') tiefe++;
            if (anweisung[index] == ')') tiefe--;
            if (tiefe < klammern.Count) return anweisung[start..index];
        }

        return anweisung[start..];
    }

    private static bool HatAusnahme(string schluessel) =>
        Ausnahmen.TryGetValue(schluessel, out var grund) && !string.IsNullOrWhiteSpace(grund);

    private sealed record Lesung(string Datei, string Schluessel, string Sql, bool IstGefiltert);
}
