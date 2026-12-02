using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// I7 der Angriffsmatrix I0019-I0021, ADR-0043 „Durchsetzung“: jede SQL-Anweisung über dbo.Benutzer schließt Gelöschte aus
// oder steht hier mit Grund; ein neuer Text ohne eins von beidem macht den Test rot.
[TestFixture]
public class GeloeschtFilterSqlTests
{
    private static readonly Dictionary<string, string> Ausnahmen = new()
    {
        ["BenutzerRepository.cs/ZaehleSuperadmins"] = "der Superadmin ist nie gelöscht (CK_Benutzer_Superadmin_nicht_geloescht)",
        ["BenutzerRepository.cs/SperreUndZaehleSuperadmins"] = "der Superadmin ist nie gelöscht",
        ["BenutzerRepository.cs/LegeSuperadminAn"] = "legt an, liest keinen Benutzer",
        ["BenutzerRepository.cs/LegeBenutzerAn"] = "legt an, liest keinen Benutzer",
        ["BenutzerRepository.cs/LegeSitzungDesSuperadminsAn"] = "der Superadmin ist nie gelöscht",
        ["NotwegBenutzerRepository.cs/ErsetzeSuperadminHash"] = "der Superadmin ist nie gelöscht",
        ["BenutzerRepository.Stilllegung.cs/SperreZielNachKuerzel"] = "Löschen liest Gelöschte, um „bereits gelöscht“ (409) statt „unbekannt“ zu melden",
        ["BenutzeranzeigeRepository.cs/LiesAnzeigenNachIds"] = "Namensauflösung der Spur: Gelöschte bleiben mit Kürzel und Name lesbar",
        ["BoardInfoRepository.cs/LiesStand"] = "Spur: der letzte Änderer bleibt lesbar",
        ["PersonenverzeichnisRepository.cs/LiesListenseite"] = "Merkmal „mit Benutzer“ der Personenliste; die Person bleibt in der Liste",
        ["BenutzerverzeichnisRepository.cs/Listenfilter"] = "Liste des Superadmin zeigt Gelöschte mit Zustand „gelöscht“",
        ["BenutzerRepository.Passwortsetzung.cs/LiesZielNachKuerzel"] = "Neusetzen liest Gelöschte, um 409 benutzer.geloescht statt 404 zu melden (ADR-0043); das UPDATE filtert",
        ["BenutzerverlaufRepository.cs/LiesBetroffenenNachKuerzel"] = "Verlauf eines Gelöschten bleibt lesbar, er endet mit benutzer.geloescht (R00036)",
        ["BenutzerverlaufRepository.cs/LiesNeuesteEreignisse"] = "Namensauflösung der Spur: auch gelöschte Handelnde bleiben lesbar",
        ["ApiKeyRepository.cs/SperreBenutzer"] = "sperrt den angemeldeten Aufrufer beim Anlegen eines Keys; seine Auflösung schließt Gelöschte schon aus"
    };

    [Test]
    public void Wenn_alle_sql_texte_ueber_dbo_Benutzer_abgetastet_werden_dann_filtern_sie_Geloeschte_oder_stehen_mit_Grund_auf_der_Ausnahmeliste()
    {
        var ueberBenutzer = SqlTexteUeberBenutzer().ToList();

        var ohneFilterUndOhneGrund = ueberBenutzer
            .Where(text => !SchliesstGeloeschteAus(text.Sql))
            .Select(text => text.Schluessel)
            .Where(schluessel => !Ausnahmen.ContainsKey(schluessel));
        var verwaisteAusnahmen = Ausnahmen.Keys.Except(ueberBenutzer.Select(text => text.Schluessel));

        Assert.That(ohneFilterUndOhneGrund, Is.Empty, "SQL über dbo.Benutzer ohne „GeloeschtAm IS NULL“ und ohne Ausnahme");
        Assert.That(verwaisteAusnahmen, Is.Empty, "Ausnahme ohne zugehörigen SQL-Text");
        Assert.That(ueberBenutzer, Has.Count.GreaterThanOrEqualTo(17), "Positivkontrolle: die Abtastung findet die bekannten Fundstellen");
    }

    [Test]
    public void Wenn_die_Pruefung_einen_Text_ohne_Bedingung_sieht_dann_erkennt_sie_ihn_und_ein_CASE_zaehlt_nicht_als_Filter()
    {
        const string ohne = "SELECT b.Id FROM dbo.Benutzer b WHERE b.Id = @Id;";
        const string nurImCase = "SELECT CASE WHEN b.GeloeschtAm IS NULL THEN 0 ELSE 1 END FROM dbo.Benutzer b WHERE b.Id = @Id;";
        const string mit = "SELECT b.Id FROM dbo.Benutzer b WHERE b.Id = @Id AND b.GeloeschtAm IS NULL;";

        Assert.That((SchliesstGeloeschteAus(ohne), SchliesstGeloeschteAus(nurImCase), SchliesstGeloeschteAus(mit)), Is.EqualTo((false, false, true)));
    }

    private static bool SchliesstGeloeschteAus(string sql) =>
        Regex.IsMatch(sql, @"\b(WHERE|AND)\s+(\w+\.)?GeloeschtAm\s+IS\s+NULL\b", RegexOptions.IgnoreCase);

    private static IEnumerable<(string Schluessel, string Sql)> SqlTexteUeberBenutzer()
    {
        var quelltext = Quelltext.Finde();
        foreach (var projekt in new[] { "KanbanE.BL", "KanbanE.Web" })
        {
            var ordner = Path.Combine(quelltext.Wurzel.FullName, projekt);
            foreach (var datei in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories)
                .Where(datei => !datei.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                var inhalt = File.ReadAllText(datei);
                foreach (Match treffer in Regex.Matches(inhalt, "const string (\\w+) = \\$*\"\"\"(.*?)\"\"\"", RegexOptions.Singleline))
                {
                    var nenntBenutzertabelle = Regex.IsMatch(treffer.Groups[2].Value, @"dbo\.Benutzer\b");
                    if (nenntBenutzertabelle)
                    {
                        yield return ($"{Path.GetFileName(datei)}/{treffer.Groups[1].Value}", treffer.Groups[2].Value);
                    }
                }
            }
        }
    }
}
