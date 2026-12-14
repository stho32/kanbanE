using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Tests.Aufgaben.Lesen;

[TestFixture]
public sealed class AnsichtenlisteTests
{
    [Test]
    public void Wenn_die_Ansichten_einer_Aufgabe_gerechnet_werden_dann_sind_es_Inhalt_Zeiten_Details_und_Verlauf_zuletzt()
    {
        var ansichten = Ansichtenliste.Rechne(Ansichtenbefund.Keiner);

        var namen = new List<string>();
        foreach (var name in ansichten)
        {
            namen.Add(name);
        }

        Assert.That(namen, Is.EqualTo(new[] { "inhalt", "zeiten", "details", "verlauf" }));
        Assert.That(ansichten.Ansichtenanzahl, Is.EqualTo(4));
        Assert.That(ansichten[ansichten.Ansichtenanzahl - 1], Is.EqualTo("verlauf"));
    }

    [Test]
    public void Wenn_Daten_da_sind_dann_stehen_Kosten_Commits_und_Laeufe_in_der_Reihenfolge_des_Auftrags_vor_dem_Verlauf_ueber_alle_acht_Befunde()
    {
        foreach (var hatKosten in new[] { false, true })
        {
            foreach (var hatCommits in new[] { false, true })
            {
                foreach (var hatLaeufe in new[] { false, true })
                {
                    var erwartet = Erwartet(hatKosten, hatCommits, hatLaeufe);

                    var ansichten = Ansichtenliste.Rechne(new Ansichtenbefund(hatKosten, hatCommits, hatLaeufe));

                    var namen = new List<string>();
                    foreach (var name in ansichten)
                    {
                        namen.Add(name);
                    }

                    Assert.That(namen, Is.EqualTo(erwartet), $"{hatKosten} {hatCommits} {hatLaeufe}");
                }
            }
        }
    }

    private static List<string> Erwartet(bool hatKosten, bool hatCommits, bool hatLaeufe)
    {
        var erwartet = new List<string> { "inhalt", "zeiten", "details" };
        var wahlfreie = new[] { (hatKosten, "kosten"), (hatCommits, "commits"), (hatLaeufe, "laeufe") };
        erwartet.AddRange(wahlfreie.Where(eintrag => eintrag.Item1).Select(eintrag => eintrag.Item2));
        erwartet.Add("verlauf");
        return erwartet;
    }
}
