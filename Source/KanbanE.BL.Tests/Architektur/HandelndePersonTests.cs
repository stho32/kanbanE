using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00111 K8, K9 (I0032, F0064, B1117, B1118), A00120 Invarianten 2 und 3, ADR-0072 Festlegung 5: die Person einer Handlung kommt aus dem Wert
// Handelnde, nie aus dem Benutzer, und Rechte, Sichtbarkeit und Instanzrecht lesen die handelnde Person nie.
[TestFixture]
public class HandelndePersonTests
{
    private static readonly ImmutableArray<string> OrdnerDerPersonenableitung = ["Benutzer", "Benutzerverwaltung", "Personen"];

    // Datei → Grund. Die Rechteverwaltung läuft mit Sitzung oder mit einem Key als eigene Person, nie als Agent (der Wächter wirft): dort ist die eigene Person die handelnde
    // (ADR-0072 Festlegung 5, ADR-0101 Festlegung 6).
    private static readonly Dictionary<string, string> AusnahmenDerEigenenPerson = new()
    {
        [Pfad("Boards/Rechte/Verwaltung/RechtSetzen.cs")] = "Rechte setzen läuft nie als Agent (Wächter); der Handelnde ist der Benutzer selbst",
        [Pfad("Boards/Rechte/Verwaltung/RechtEntziehen.cs")] = "Rechte entziehen läuft nie als Agent (Wächter); der Handelnde ist der Benutzer selbst",
        [Pfad("Boards/Rechte/Verwaltung/AlleRechteEntziehen.cs")] = "Rechte entziehen läuft nie als Agent (Wächter); der Handelnde ist der Benutzer selbst"
    };

    // ADR-0101 Festlegung 1: das Prädikat der Agentenregeln. Rechte, Sichtbarkeit und Instanzrecht lesen es nie; die erlaubte Liste ist leer — #44 und #45 tragen ihre Stelle mit Begründung ein.
    private static readonly Dictionary<string, string> ErlaubtDasPraedikat = [];

    private static readonly Regex PraedikatLesen = new(@"^(?!\s*(using|namespace)\b).*\bHandeltAlsAgent\b", RegexOptions.Multiline);

    private static readonly Regex HandelndeLesen = new(@"^(?!\s*(using|namespace)\b).*(\bHandelnde\b|\bHandelnder\b|\bHandelndePersonId\b|\bHandelndePersonIdPflicht\b)", RegexOptions.Multiline);

    [Test]
    public void Wenn_der_Quelltext_der_BL_abgetastet_wird_dann_leitet_keine_Schreibanweisung_die_Person_aus_dem_Benutzer_ab()
    {
        var verstoesse = SqlTexteDerBL()
            .Where(text => LeitetPersonAusBenutzerAb(text.Sql) && !IstInOrdnerDerPersonenableitung(text.Datei))
            .Select(text => $"{text.Datei}/{text.Name}")
            .ToList();

        Assert.That(verstoesse, Is.Empty, "b.PersonId in INSERT/UPDATE/MERGE außerhalb von Benutzer, Benutzerverwaltung und Personen");
        Assert.That(SqlTexteDerBL().Count(text => Regex.IsMatch(text.Sql, @"\b(INSERT|UPDATE)\b")), Is.GreaterThanOrEqualTo(30),
            "Positivkontrolle: die Abtastung findet die Schreibanweisungen");
    }

    [Test]
    public void Wenn_der_Quelltext_der_BL_abgetastet_wird_dann_liest_nur_die_benannte_Liste_die_EigenePersonId_ausserhalb_der_Personenordner()
    {
        var quelltext = Quelltext.Finde();

        var fundstellen = quelltext.Fundstellen("KanbanE.BL", new Regex(@"\bEigenePersonId\b"))
            .Where(fund => !IstInOrdnerDerPersonenableitung(fund.Datei))
            .Select(fund => fund.Datei)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.That(fundstellen, Is.EqualTo(AusnahmenDerEigenenPerson.Keys.Order(StringComparer.Ordinal).ToList()),
            "EigenePersonId außerhalb von Benutzer, Benutzerverwaltung und Personen steht nur auf der benannten Liste, und jeder Eintrag der Liste ist nötig");
    }

    [TestCase("INSERT INTO dbo.X (A, P) SELECT @A, b.PersonId FROM dbo.Benutzer b WHERE b.Id = @B;", true)]
    [TestCase("INSERT INTO dbo.X (A, P) SELECT @A, bb.PersonId FROM dbo.Benutzer AS bb WHERE bb.Id = @B;", true)]
    [TestCase("UPDATE t SET P = b.PersonId FROM dbo.X t JOIN dbo.Benutzer b ON b.Id = @B;", true)]
    [TestCase("INSERT INTO dbo.X (A, P) SELECT @A, @PersonId FROM dbo.Benutzer b WHERE b.Id = @B;", false)]
    [TestCase("SELECT p.Kuerzel FROM dbo.Benutzer b JOIN dbo.Person p ON p.Id = b.PersonId;", false)]
    [TestCase("INSERT INTO dbo.X (A) VALUES (@A); -- b.PersonId", false)]
    [TestCase("INSERT INTO dbo.X (A) VALUES (@A);\nSELECT p.Id FROM dbo.Benutzer b JOIN dbo.Person p ON p.Id = b.PersonId;", false)]
    public void Wenn_die_Pruefung_eine_Anweisung_sieht_dann_erkennt_sie_die_Ableitung_der_Person_aus_dem_Benutzer(string sql, bool erwartet)
    {
        Assert.That(LeitetPersonAusBenutzerAb(sql), Is.EqualTo(erwartet));
    }

    private static readonly string[] RechteUndSichtbarkeit =
    [
        Pfad("Boards/Rechte/"), Pfad("Boards/Platzierung/"), Pfad("Benutzer/Instanzrecht.cs"), Pfad("Aufgaben/Bearbeitungsrecht.cs"),
        Pfad("Boards/Ansicht/SichtbareBoardsLesen.cs")
    ];

    // B1515 (I0046): das Prädikat HandeltAlsAgent steht in keiner Rechte- oder Sichtbarkeitsdatei; Handelnde wird für Agentenregeln nur über das Prädikat gelesen.
    [Test]
    public void Wenn_der_Quelltext_abgetastet_wird_dann_liest_keine_Rechte_oder_Sichtbarkeitsdatei_das_Praedikat_HandeltAlsAgent()
    {
        var quelltext = Quelltext.Finde();

        var alle = quelltext.Fundstellen("KanbanE.BL", PraedikatLesen).ToList();
        var verstoesse = alle
            .Where(fund => RechteUndSichtbarkeit.Any(teil => fund.Datei.StartsWith(teil, StringComparison.Ordinal)))
            .Where(fund => !ErlaubtDasPraedikat.ContainsKey(fund.Datei))
            .Select(fund => $"{fund.Datei}:{fund.Zeile}")
            .ToList();

        Assert.That(verstoesse, Is.Empty, "Rechte, Instanzrecht und Sichtbarkeit lesen HandeltAlsAgent nie (ADR-0101 Festlegung 1); die Schreiber der Rechte rufen den Wächter des Zugangs");
        Assert.That(alle.Select(fund => fund.Datei).Distinct(), Is.EquivalentTo(new[] { Pfad("Benutzer/AngemeldeterBenutzer.cs"), Pfad("Boards/Einstellungen/Boardeinstellungszugang.cs"),
            Pfad("Wege/Agentensperre.cs") }), "Positivkontrolle: die Abtastung findet das Prädikat an genau seinen drei Stellen");
        Assert.That(ErlaubtDasPraedikat, Is.Empty, "die erlaubte Liste ist leer; ein Eintrag braucht eine Begründung und die Entscheidung des architekt");
    }

    [Test]
    public void Wenn_die_Pruefung_einen_Text_mit_HandeltAlsAgent_sieht_dann_erkennt_sie_ihn()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PraedikatLesen.IsMatch("var istAgent = aufrufer.HandeltAlsAgent;"), Is.True);
            Assert.That(PraedikatLesen.IsMatch("if (benutzer.HandeltAlsAgent) { }"), Is.True);
            Assert.That(PraedikatLesen.IsMatch("benutzer.HandeltAlsAgentX"), Is.False);
            Assert.That(PraedikatLesen.IsMatch("using KanbanE.BL.Boards.Einstellungen;"), Is.False);
        });
    }

    [Test]
    public void Wenn_der_Quelltext_abgetastet_wird_dann_liest_keine_Rechte_oder_Sichtbarkeitsdatei_die_handelnde_Person()
    {
        var quelltext = Quelltext.Finde();
        var rechteUndSichtbarkeit = RechteUndSichtbarkeit;

        var verstoesse = quelltext.Fundstellen("KanbanE.BL", HandelndeLesen)
            .Where(fund => rechteUndSichtbarkeit.Any(teil => fund.Datei.StartsWith(teil, StringComparison.Ordinal)))
            .Select(fund => $"{fund.Datei}:{fund.Zeile}")
            .ToList();

        Assert.That(verstoesse, Is.Empty, "Rechte, Instanzrecht und Sichtbarkeit lesen Handelnde nie (ADR-0072 Festlegung 5)");
        Assert.That(quelltext.Fundstellen("KanbanE.BL", HandelndeLesen), Has.Count.GreaterThanOrEqualTo(10), "Positivkontrolle: die Abtastung findet die Schreibstellen");
    }

    [Test]
    public void Wenn_der_Quelltext_der_Web_abgetastet_wird_dann_liest_nur_die_Anmeldung_den_Wert_Handelnde()
    {
        var quelltext = Quelltext.Finde();

        var dateien = quelltext.Fundstellen("KanbanE.Web", HandelndeLesen).Select(fund => fund.Datei).Distinct().Order(StringComparer.Ordinal).ToList();

        Assert.That(dateien, Is.EqualTo(new[] { Pfad("Anmeldung/Anmeldeendpunkt.cs"), Pfad("Anmeldung/Anmeldepflicht.cs") }),
            "kein Endpunkt entscheidet über Rechte mit der handelnden Person");
    }

    [Test]
    public void Wenn_die_Pruefung_einen_Rechtetext_mit_Handelnde_sieht_dann_erkennt_sie_ihn()
    {
        Assert.Multiple(() =>
        {
            Assert.That(HandelndeLesen.IsMatch("var art = benutzer.Handelnde?.Art;"), Is.True);
            Assert.That(HandelndeLesen.IsMatch("benutzer.HandelndePersonId"), Is.True);
            Assert.That(HandelndeLesen.IsMatch("var handelndenaufloesung = new Handelndenaufloesung(x);"), Is.False);
            Assert.That(HandelndeLesen.IsMatch("benutzer.EigenePersonId"), Is.False);
            Assert.That(HandelndeLesen.IsMatch("using KanbanE.BL.Benutzer.Handelnde;"), Is.False, "ein Namensraum ist kein Lesen");
        });
    }

    private static string Pfad(string pfad) => pfad.Replace('/', Path.DirectorySeparatorChar);

    private static bool IstInOrdnerDerPersonenableitung(string datei) =>
        OrdnerDerPersonenableitung.Any(ordner => datei.StartsWith(ordner + Path.DirectorySeparatorChar, StringComparison.Ordinal));

    // Nur Anweisungen, die schreiben, zählen: ein lesendes SELECT darf die Person des Benutzers nennen (Anzeige „über Key von“).
    private static bool LeitetPersonAusBenutzerAb(string sql)
    {
        var ohneKommentare = Regex.Replace(sql, @"--[^\r\n]*", "");
        var anweisungen = ohneKommentare.Split(';');
        return anweisungen.Any(LeitetEineSchreibanweisungDiePersonAusDemBenutzerAb);
    }

    private static bool LeitetEineSchreibanweisungDiePersonAusDemBenutzerAb(string anweisung)
    {
        var schreibt = Regex.IsMatch(anweisung, @"\b(INSERT|UPDATE|MERGE)\b", RegexOptions.IgnoreCase);
        if (!schreibt)
        {
            return false;
        }

        foreach (Match alias in Regex.Matches(anweisung, @"dbo\.Benutzer\s+(?:AS\s+)?(?<alias>\w+)", RegexOptions.IgnoreCase))
        {
            var name = alias.Groups["alias"].Value;
            var istSchluesselwort = Regex.IsMatch(name, @"^(WITH|ON|WHERE|JOIN|SET|INNER|LEFT|CROSS|OUTPUT)$", RegexOptions.IgnoreCase);
            if (istSchluesselwort)
            {
                continue;
            }

            var leitetAb = Regex.IsMatch(anweisung, $@"\b{Regex.Escape(name)}\.PersonId\b", RegexOptions.IgnoreCase);
            if (leitetAb)
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<(string Datei, string Name, string Sql)> SqlTexteDerBL()
    {
        var quelltext = Quelltext.Finde();
        var ordner = Path.Combine(quelltext.Wurzel.FullName, "KanbanE.BL");
        foreach (var pfad in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories)
                     .Where(pfad => !pfad.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
        {
            var datei = Path.GetRelativePath(ordner, pfad);
            foreach (Match treffer in Regex.Matches(File.ReadAllText(pfad), "(?:const string|string|var) (\\w+) = \\$*\"\"\"(.*?)\"\"\"", RegexOptions.Singleline))
            {
                yield return (datei, treffer.Groups[1].Value, treffer.Groups[2].Value);
            }
        }
    }
}
