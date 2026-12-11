using System.Reflection;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Tests.Architektur;

// Angriffsmatrix I0233 R4 und S1: die Abfragen, die für jeden Zugang laufen, nennen weder den Anmeldenamen noch den Zustand der Anmeldung noch das Anlegedatum;
// der Anmeldename steht nur in den zwei Abfragen des Superadmin mit Sitzung. Jede SQL-Konstante des Verzeichnisses ist hier aufgeführt: eine neue steht erst dann
// in keiner Liste, wenn jemand sie bewusst einordnet.
[TestFixture]
public class AnmeldeangabenNurImZweigDesSuperadminSqlTests
{
    private static readonly string[] Anmeldeangaben = ["Anmeldename", "MussPasswortAendern", "AngelegtAm", "IstSuperadmin", "PasswortHash"];

    private static readonly string[] FuerJedenZugang = ["LiesListenseite", "ZaehleListe", "SucheKuerzelOderName", "Listenkopf", "Listenende", "ZaehleKopf", "Filter",
        "SucheEndetBeiNameUndKuerzel"];

    private static readonly string[] NurFuerDenSuperadminMitSitzung = ["LiesListenseiteMitAnmeldenamensuche", "ZaehleListeMitAnmeldenamensuche", "SucheEndetBeimAnmeldenamen"];

    [Test]
    public void Wenn_die_sql_konstanten_des_verzeichnisses_abgetastet_werden_dann_sind_alle_eingeordnet_und_die_fuer_jeden_zugang_kennen_keine_anmeldeangabe()
    {
        var konstanten = Konstanten();

        Assert.That(konstanten.Keys, Is.EquivalentTo(FuerJedenZugang.Concat(NurFuerDenSuperadminMitSitzung)), "neue SQL-Konstante ohne Einordnung");
        foreach (var name in FuerJedenZugang)
        {
            foreach (var angabe in Anmeldeangaben)
            {
                Assert.That(konstanten[name], Does.Not.Contain(angabe), $"{name} liest für jeden Zugang und darf {angabe} nicht nennen");
            }
        }
    }

    [Test]
    public void Wenn_die_abfragen_des_superadmin_abgetastet_werden_dann_nennen_sie_nur_den_anmeldenamen_zusaetzlich()
    {
        var konstanten = Konstanten();

        foreach (var name in new[] { "LiesListenseiteMitAnmeldenamensuche", "ZaehleListeMitAnmeldenamensuche" })
        {
            Assert.That(konstanten[name], Does.Contain("b.Anmeldename COLLATE Latin1_General_100_CI_AI_SC"), name);
            Assert.That(konstanten[name], Does.Not.Contain("MussPasswortAendern").And.Not.Contain("AngelegtAm").And.Not.Contain("IstSuperadmin"), name + ": nur der Suchtext");
            Assert.That(konstanten[name], Does.Contain("CHARINDEX").And.Not.Contain("LIKE"), name);
            Assert.That(konstanten[name], Does.Not.Contain("ORDER BY p.Name    COLLATE Latin1_General_100_CI_AS_SC,\n                  b."), name + ": nie nach der Anmeldung sortieren");
        }
    }

    [Test]
    public void Wenn_die_sortierung_der_seiten_abgetastet_wird_dann_haengt_sie_an_name_und_kuerzel_und_nie_an_der_anmeldung()
    {
        var konstanten = Konstanten();

        foreach (var name in new[] { "LiesListenseite", "LiesListenseiteMitAnmeldenamensuche" })
        {
            var sortierung = konstanten[name][konstanten[name].IndexOf("ORDER BY", StringComparison.Ordinal)..];
            Assert.That(sortierung, Does.Not.Contain("b."), name);
        }
    }

    private static Dictionary<string, string> Konstanten() => typeof(PersonenverzeichnisRepository)
        .GetFields(BindingFlags.NonPublic | BindingFlags.Static)
        .Where(feld => (feld.IsLiteral || feld.IsInitOnly) && feld.FieldType == typeof(string))
        .ToDictionary(feld => feld.Name, feld => (string)feld.GetValue(null)!);
}
