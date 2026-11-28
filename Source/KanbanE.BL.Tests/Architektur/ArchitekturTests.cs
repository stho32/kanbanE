namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public class ArchitekturTests
{
    private static readonly string[] VerboteneOberordner =
    [
        "Operations", "Integrations", "Models", "Interfaces", "Common", "Shared", "Helpers", "Utils", "Services", "Extensions", "Dtos"
    ];

    private static readonly string[] Testhilfeordner = ["Testhilfen", "Architektur"];

    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void R1_die_solution_enthaelt_genau_die_sechs_projekte_aus_adr_0009()
    {
        string[] erwartet =
        [
            "KanbanE.AcceptanceTests", "KanbanE.BL", "KanbanE.BL.IntegrationTests", "KanbanE.BL.Tests", "KanbanE.Tools", "KanbanE.Web"
        ];

        Assert.That(_quelle.ProjekteDerSolution(), Is.EqualTo(erwartet));
    }

    [Test]
    public void R2_die_bl_verweist_weder_auf_ein_projekt_noch_auf_asp_net_core()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_quelle.Projektverweise("KanbanE.BL"), Is.Empty);
            Assert.That(_quelle.Paketverweise("KanbanE.BL").Where(name => name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)), Is.Empty);
        });
    }

    [Test]
    public void R2_kein_quelltext_der_bl_nutzt_asp_net_core()
    {
        var mitAspNetCore = _quelle.DateienMitText("KanbanE.BL", "Microsoft.AspNetCore");

        Assert.That(mitAspNetCore, Is.Empty);
    }

    [Test]
    public void R2_kein_testprojekt_bindet_die_web_assembly()
    {
        string[] testprojekte = ["KanbanE.BL.Tests", "KanbanE.BL.IntegrationTests", "KanbanE.AcceptanceTests"];

        foreach (var testprojekt in testprojekte)
        {
            Assert.That(_quelle.Projektverweise(testprojekt), Does.Not.Contain("KanbanE.Web"), testprojekt);
        }
    }

    [Test]
    public void R3_die_obersten_ordner_der_bl_sind_topics_und_keine_technischen_sammelordner()
    {
        var verboten = _quelle.ObersteOrdner("KanbanE.BL").Intersect(VerboteneOberordner);

        Assert.That(verboten, Is.Empty);
    }

    [Test]
    public void R4_sql_client_steht_nur_im_datenzugriff_in_den_migrationen_oder_in_einem_repository()
    {
        var abseits = _quelle.DateienMitText("KanbanE.BL", "Microsoft.Data.SqlClient")
            .Where(pfad => !pfad.StartsWith("Datenzugriff" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(pfad => !pfad.StartsWith("Migrationen" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(pfad => !Path.GetFileNameWithoutExtension(pfad).EndsWith("Repository", StringComparison.Ordinal));

        Assert.That(abseits, Is.Empty);
    }

    [TestCase("KanbanE.BL.Tests")]
    [TestCase("KanbanE.BL.IntegrationTests")]
    public void R5_jeder_oberste_testordner_spiegelt_einen_topic_der_bl(string testprojekt)
    {
        var topics = _quelle.ObersteOrdner("KanbanE.BL");
        var ohneGegenstueck = _quelle.ObersteOrdner(testprojekt)
            .Except(Testhilfeordner)
            .Except(topics);

        Assert.That(ohneGegenstueck, Is.Empty, testprojekt);
    }
}
