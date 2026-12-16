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
        ["HistorienpersonenRepository.cs/LiesPersonen"] = "Namensauflösung der Spur: wer einen Spaltenwechsel schrieb, bleibt mit heutigem Kürzel und Namen lesbar, auch als gelöschter Benutzer; nur Person, nie Anmeldename (R00157)",
        ["BenutzeranzeigeRepository.cs/LiesAnzeigenNachIds"] = "Namensauflösung der Spur: Gelöschte bleiben mit Kürzel und Name lesbar",
        ["ArchivierteBoardsRepository.cs/LiesArchivierteSeite"] = "Spur: die archivierende Person bleibt auch als gelöschter Benutzer mit Kürzel und Name lesbar (JOIN auf die Spur, kein Filter)",
        ["BoardInfoRepository.cs/LiesStand"] = "Spur: der letzte Änderer bleibt lesbar",
        ["FortschrittRepository.cs/SperreStand"] = "Spur: der Eigentümer des Keys bleibt als „über Key von“ lesbar, auch wenn sein Benutzer gelöscht wurde (R00111 K12).",
        ["AufgabenleseRepository.cs/LiesKopf"] = "Spur: der Eigentümer des Keys bleibt als „über Key von“ lesbar, auch wenn sein Benutzer gelöscht wurde (R00111 K12).",
        ["KommentarleseRepository.cs/LiesSeiteRueckwaerts"] = "Spur: der Eigentümer des Keys bleibt als „über Key von“ lesbar, auch wenn sein Benutzer gelöscht wurde (R00111 K12).",
        ["PersonenverzeichnisRepository.cs/Listenkopf"] = "Merkmal „mit Benutzer“ der Personenliste; die Person bleibt in der Liste",
        ["AnmeldungsverzeichnisRepository.cs/LiesAnmeldungenKopf"] = "Der Superadmin sieht auch die Anmeldung eines gelöschten Benutzers, mit Zustand „gelöscht“ (R00093); nur die Personen der gelesenen Seite",
        ["PersonenverzeichnisRepository.cs/ZaehleKopf"] = "Gesamtzahl derselben Liste: Merkmal „mit Benutzer“ und Filter nach gewählter Anmeldung, die Person bleibt gezählt",
        ["PersonenverzeichnisRepository.cs/SucheKuerzelOderName"] = "Merkmal „mit Benutzer“ der Personensuche, wie in der Personenliste; die Person bleibt Treffer",
        ["BenutzerverzeichnisRepository.cs/Listenfilter"] = "Liste des Superadmin zeigt Gelöschte mit Zustand „gelöscht“",
        ["BenutzerRepository.Passwortsetzung.cs/LiesZielNachKuerzel"] = "Neusetzen liest Gelöschte, um 409 benutzer.geloescht statt 404 zu melden (ADR-0043); das UPDATE filtert",
        ["BenutzerverlaufRepository.cs/LiesBetroffenenNachKuerzel"] = "Verlauf eines Gelöschten bleibt lesbar, er endet mit benutzer.geloescht (R00036)",
        ["BenutzerverlaufRepository.cs/LiesNeuesteEreignisse"] = "Namensauflösung der Spur: auch gelöschte Handelnde bleiben lesbar",
        ["KuerzelwechselRepository.cs/SperrePersonNachKuerzel"] = "Kürzel jeder Person, auch eines gelöschten Benutzers: die Person bleibt, ihr Kürzel ist änderbar (R00052)",
        ["KuerzelwechselRepository.cs/LiesPersonNachKuerzel"] = "dieselbe Auswahl wie SperrePersonNachKuerzel, nur ohne Sperre: Folgen zählen (R00052)",
        ["PersonenRepository.Zustand.cs/SperrePersonNachKuerzel"] = "Zustandswechsel liest die Benutzerzeile, um 409 hat-benutzer und benutzer-geloescht zu melden (R00054); gelöscht ist hier ein Merkmal, kein Filter",
        ["PersonenRepository.Anmeldungseinrichtung.cs/LiesPersonNachKuerzelOhneSperre"] = "Anmeldung einrichten liest die Benutzerzeile, um 409 hat-benutzer und benutzer-geloescht zu melden (R00059); dieselbe Auswahl wie die Sperre, nur ohne Sperre",
        ["PersonenRepository.Anmeldungseinrichtung.cs/SperrePersonNachId"] = "Anmeldung einrichten liest die Benutzerzeile unter der Sperre, um 409 hat-benutzer und benutzer-geloescht zu melden (R00059); gelöscht ist hier ein Merkmal, kein Filter",
        ["VerlaufsverweiseRepository.cs/LiesVerweise"] = "Spur: wer einen Eintrag des Aufgabenverlaufs schrieb, bleibt auch als gelöschter Benutzer mit Kürzel und Name lesbar (JOIN auf die Person, kein Filter; nur die Personen der gelesenen Seite)",
        ["AblageRepository.cs/sql"] = "Verlauf der Ablageordner: ein gelöschter Benutzer bleibt als „festgelegt von“ mit Kürzel sichtbar (JOIN auf die Spur, kein Filter)",
        ["TranskripterfassungRepository.cs/sql"] = "Vorgabe „Transkripte erfassen“: ein gelöschter Benutzer bleibt als „zuletzt gesetzt von“ mit Kürzel sichtbar (JOIN auf die Spur, kein Filter)",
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

    // Härtung Security-Review #21 (I7): Kommentare zählen nicht, der Filter gehört zum Alias von dbo.Benutzer, ein OR auf oberster
    // Ebene hebt ihn auf. Je Zeile: Text → erwartetes Urteil.
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WHERE b.Id = @Id --AND b.GeloeschtAm IS NULL\n;", false)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WHERE b.Id = @Id /* AND b.GeloeschtAm IS NULL */;", false)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WHERE b.Id = @Id /* mehrzeilig\n AND b.GeloeschtAm IS NULL\n */;", false)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b JOIN dbo.Board x ON x.Id = @B WHERE b.Id = @Id AND x.GeloeschtAm IS NULL;", false)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer AS b JOIN dbo.Board x ON x.Id = @B WHERE b.Id = @Id AND x.GeloeschtAm IS NULL;", false)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WHERE b.Id = @Id OR b.Anmeldename = @A AND b.GeloeschtAm IS NULL;", false)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WHERE b.GeloeschtAm IS NULL\n OR b.Id = @Id;", false)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WHERE b.GeloeschtAm IS NULL AND (b.Id = @Id OR b.Anmeldename = @A);", true)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b JOIN dbo.Board x ON x.Id = @B AND x.GeloeschtAm IS NULL WHERE b.Id = @Id AND b.GeloeschtAm IS NULL;", true)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WITH (UPDLOCK, ROWLOCK) WHERE b.Id = @Id AND b.GeloeschtAm IS NULL;", true)]
    [TestCase("SELECT Id FROM dbo.Benutzer WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND GeloeschtAm IS NULL;", true)]
    [TestCase("UPDATE dbo.Benutzer SET MussPasswortAendern = 1 WHERE Id = @Id AND GeloeschtAm IS NULL;", true)]
    [TestCase("SELECT p.Name FROM dbo.Person p JOIN dbo.Benutzer b ON b.PersonId = p.Id AND b.GeloeschtAm IS NULL WHERE p.Id = @Id;", true)]
    [TestCase("SELECT b.Id FROM dbo.Benutzer b WHERE b.Kommentar = '-- AND b.GeloeschtAm IS NULL';", false)]
    public void Wenn_der_Filter_auskommentiert_fremd_gebunden_oder_durch_OR_aufgehoben_ist_dann_zaehlt_er_nicht(string sql, bool erwartet)
    {
        Assert.That(SchliesstGeloeschteAus(sql), Is.EqualTo(erwartet));
    }

    private static readonly HashSet<string> KeinAlias = new(StringComparer.OrdinalIgnoreCase)
    {
        "WHERE", "SET", "JOIN", "INNER", "LEFT", "RIGHT", "CROSS", "ON", "WITH", "OUTPUT", "VALUES", "ORDER", "GROUP", "UNION", "SELECT"
    };

    // Ein Filter zählt nur außerhalb von Kommentaren und Zeichenketten, nur wenn er an dbo.Benutzer gebunden ist (Alias, Tabellenname
    // oder unqualifiziert — SQL Server weist eine mehrdeutige Spalte ab) und wenn kein OR auf oberster Ebene ihn aufhebt.
    private static bool SchliesstGeloeschteAus(string sql)
    {
        var code = OhneKommentareUndZeichenketten(sql);
        var hatOderAufObersterEbene = OderAufObersterEbene(code);
        if (hatOderAufObersterEbene)
        {
            return false;
        }

        var gebunden = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "", "Benutzer", "dbo.Benutzer" };
        foreach (Match treffer in Regex.Matches(code, @"dbo\.Benutzer\b(?:\s+WITH\s*\([^)]*\))?\s+(?:AS\s+)?(\w+)", RegexOptions.IgnoreCase))
        {
            var alias = treffer.Groups[1].Value;
            if (!KeinAlias.Contains(alias))
            {
                gebunden.Add(alias);
            }
        }

        return Regex.Matches(code, @"\b(WHERE|AND)\s+((?:\w+\.)*)GeloeschtAm\s+IS\s+NULL\b", RegexOptions.IgnoreCase)
            .Any(filter => gebunden.Contains(filter.Groups[2].Value.TrimEnd('.')));
    }

    private static string OhneKommentareUndZeichenketten(string sql)
    {
        var ohneBlock = Regex.Replace(sql, @"/\*.*?\*/", " ", RegexOptions.Singleline);
        var ohneZeichenketten = Regex.Replace(ohneBlock, "N?'(?:[^']|'')*'", "''");
        return Regex.Replace(ohneZeichenketten, "--[^\n]*", " ");
    }

    private static bool OderAufObersterEbene(string code)
    {
        var tiefe = 0;
        var flach = new System.Text.StringBuilder();
        foreach (var zeichen in code)
        {
            if (zeichen == '(')
            {
                tiefe++;
            }

            if (tiefe == 0)
            {
                flach.Append(zeichen);
            }
            else
            {
                flach.Append(' ');
            }

            if (zeichen == ')')
            {
                tiefe--;
            }
        }

        return Regex.IsMatch(flach.ToString(), @"\bOR\b", RegexOptions.IgnoreCase);
    }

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
                foreach (Match treffer in Regex.Matches(inhalt, "(?:const|static readonly) string (\\w+) = \\$*\"\"\"(.*?)\"\"\"", RegexOptions.Singleline))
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
