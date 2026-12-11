using System.Reflection;
using System.Text.RegularExpressions;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Personen;

// B0620 (R00052 Sicherheit, Angriffsmatrix I0199 P1–P3, Hinweis 4 aus #201): jede SQL-Konstante, die das Kürzel einer Person
// mit einem Wert vergleicht, tut es binär und mit gleicher Länge — abgetastet über alle Konstanten des Assemblys, nicht über Beispiele.
[TestFixture]
public sealed partial class KuerzelvergleichBinaerTests
{
    private const string Binaer = "Latin1_General_100_BIN2";

    // Suchen ordnen Treffer nach Anfang und Namen; sie lösen keine Person auf und vergleichen bewusst ohne Groß-/Kleinschreibung.
    private static readonly IReadOnlyList<string> SuchenOhneAufloesung = ["BenutzerverzeichnisRepository.", "PersonenverzeichnisRepository."];

    [Test]
    public void Wenn_eine_SQL_Konstante_ein_Personenkuerzel_vergleicht_dann_binaer_und_mit_gleicher_Laenge()
    {
        var vergleiche = KuerzelvergleicheIn(typeof(Kuerzelregel).Assembly);
        var verstoesse = vergleiche.Where(vergleich => !IstBinaerUndLaengengleich(vergleich)).Select(vergleich => vergleich.Ort).ToList();

        Assert.That(vergleiche.Select(vergleich => vergleich.Ort).Distinct().Count(), Is.GreaterThanOrEqualTo(8), "Positivkontrolle: die Abtastung findet die Lesestellen");
        Assert.That(verstoesse, Is.Empty);
    }

    [TestCase("SELECT 1 FROM dbo.Person p WHERE p.Kuerzel = @Kuerzel", false)]
    [TestCase("SELECT 1 FROM dbo.Person p WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2", false)]
    [TestCase("SELECT 1 FROM dbo.Person p WHERE p.Kuerzel = @Kuerzel AND DATALENGTH(p.Kuerzel) = DATALENGTH(@Kuerzel)", false)]
    [TestCase("SELECT 1 FROM dbo.Person p WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2 AND DATALENGTH(p.Kuerzel) = DATALENGTH(@Kuerzel)", true)]
    [TestCase("SELECT 1 FROM dbo.Kuerzelregister WHERE Kuerzel = @Kuerzel AND DATALENGTH(Kuerzel) = DATALENGTH(@Kuerzel)", true)]
    [TestCase("SELECT 1 FROM dbo.Kuerzelregister WHERE Kuerzel = @Kuerzel", false)]
    public void Wenn_die_Pruefung_eine_Konstante_bewertet_dann_erkennt_sie_fehlende_Kollation_oder_Laenge(string sql, bool erwartet)
    {
        var vergleiche = VergleicheIn("Probe", sql);

        Assert.That(vergleiche, Has.Count.EqualTo(1));
        Assert.That(IstBinaerUndLaengengleich(vergleiche[0]), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_eine_Konstante_das_Kuerzel_setzt_statt_vergleicht_dann_zaehlt_sie_nicht()
    {
        Assert.That(VergleicheIn("Probe", "UPDATE dbo.Person SET Kuerzel = @Neu WHERE Id = @Id"), Is.Empty);
    }

    private static List<Kuerzelvergleich> KuerzelvergleicheIn(Assembly assembly)
    {
        var vergleiche = new List<Kuerzelvergleich>();
        foreach (var typ in assembly.GetTypes())
        {
            var felder = typ.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            foreach (var feld in felder.Where(feld => (feld.IsLiteral || feld.IsInitOnly) && feld.FieldType == typeof(string)))
            {
                var ort = $"{typ.Name}.{feld.Name}";
                var istSuche = SuchenOhneAufloesung.Any(praefix => ort.StartsWith(praefix, StringComparison.Ordinal));
                if (!istSuche)
                {
                    vergleiche.AddRange(VergleicheIn(ort, (string)feld.GetValue(null)!));
                }
            }
        }

        return vergleiche;
    }

    private static List<Kuerzelvergleich> VergleicheIn(string ort, string sql)
    {
        var betrifftPersonenkuerzel = sql.Contains("dbo.Person", StringComparison.Ordinal) || sql.Contains("dbo.Kuerzelregister", StringComparison.Ordinal);
        if (!betrifftPersonenkuerzel)
        {
            return [];
        }

        return Vergleich().Matches(sql).Select(treffer => new Kuerzelvergleich(ort, sql, treffer.Value, treffer.Groups["spalte"].Value)).ToList();
    }

    private static bool IstBinaerUndLaengengleich(Kuerzelvergleich vergleich)
    {
        // Die Spalte des Registers ist selbst binär (B0614); Personen tragen in den Konstanten den Alias p.
        var spalteIstBinaer = vergleich.Sql.Contains("dbo.Kuerzelregister", StringComparison.Ordinal) && !vergleich.Spalte.StartsWith("p.", StringComparison.Ordinal);
        var istBinaer = spalteIstBinaer || vergleich.Ausdruck.Contains(Binaer, StringComparison.Ordinal);
        var istLaengengleich = vergleich.Sql.Contains($"DATALENGTH({vergleich.Spalte})", StringComparison.Ordinal);
        return istBinaer && istLaengengleich;
    }

    [GeneratedRegex(@"\b(?:WHERE|AND|OR|ON|WHEN)\s+(?<spalte>(?:\w+\.)?Kuerzel)\b(?:\s+COLLATE\s+\w+)?\s*=\s*(?:@\w+|\w+\.value)(?:\s+COLLATE\s+\w+)?",
        RegexOptions.CultureInvariant)]
    private static partial Regex Vergleich();

    private sealed record Kuerzelvergleich(string Ort, string Sql, string Ausdruck, string Spalte);
}
