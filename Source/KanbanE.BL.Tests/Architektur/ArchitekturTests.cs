using System.Text.RegularExpressions;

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

    [TestCase("Board", "Boards/BoardRepository.cs")]
    [TestCase("Spalte", "Boards/BoardRepository.cs")]
    [TestCase("BoardRecht", "Boards/Rechte/RechteRepository.cs")]
    [TestCase("Nummernkreis", "Nummernkreise/NummernkreisRepository.cs")]
    [TestCase("BoardEreignis", "Ereignisse/EreignisRepository.cs")]
    [TestCase("BenutzerEreignis", "Ereignisse/BenutzerEreignisRepository.cs")]
    [TestCase("BoardNutzung", "Boards/Nutzung/BoardnutzungRepository.cs")]
    [TestCase("BoardInfo", "Boards/Info/BoardInfoRepository.cs")]
    [TestCase("Platz", "Boards/Platzierung/PlatzRepository.cs")]
    [TestCase("Aufgabe", "Aufgaben/AufgabenRepository.cs")]
    [TestCase("AufgabeZustaendige", "Aufgaben/AufgabenRepository.cs")]
    [TestCase("AufgabeEreignis", "Ereignisse/EreignisRepository.cs")]
    [TestCase("Spaltenwechsel", "Ereignisse/EreignisRepository.cs")]
    public void R4_jede_Boardtabelle_hat_genau_ein_schreibendes_Repository(string tabelle, string repository)
    {
        var dateien = _quelle.QuelldateienMit("KanbanE.BL", Schreibzugriff(tabelle).IsMatch);

        var erwarteterPfad = repository.Replace('/', Path.DirectorySeparatorChar);
        Assert.That(dateien, Is.EqualTo(new[] { erwarteterPfad }));
    }

    [Test]
    public void R4_Platz_und_Aufgabe_werden_nur_im_Topic_Boards_gelesen_und_die_Folge_PlatzOben_zieht_nur_die_Platzierung()
    {
        var platzleser = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("FROM dbo.Platz", StringComparison.Ordinal));
        var aufgabenleser = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("JOIN dbo.Aufgabe ", StringComparison.Ordinal));
        var folge = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("NEXT VALUE FOR dbo.PlatzOben", StringComparison.Ordinal));

        Assert.That(platzleser, Is.EquivalentTo(new[] { Path.Combine("Boards", "Ansicht", "BoardleseRepository.cs"),
            Path.Combine("Boards", "Platzierung", "PlatzRepository.cs") }));
        Assert.That(aufgabenleser, Is.EqualTo(new[] { Path.Combine("Boards", "Ansicht", "BoardleseRepository.cs") }));
        Assert.That(folge, Is.EqualTo(new[] { Path.Combine("Boards", "Platzierung", "PlatzRepository.cs") }));
    }

    private static Regex Schreibzugriff(string tabelle)
    {
        var muster = $@"\b(?:INSERT\s+(?:INTO\s+)?|UPDATE\s+|DELETE\s+(?:FROM\s+)?|MERGE\s+(?:INTO\s+)?)dbo\.{tabelle}\b";
        return new Regex(muster, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    [Test]
    public void R4_der_Superadmin_Notweg_ist_nur_am_Programmeinstieg_verdrahtet()
    {
        var host = _quelle.QuelldateienMit("KanbanE.Web", text =>
            Regex.IsMatch(text, @"\b(SuperadminNotweg|ErsetzeSuperadminPasswortAsync|SuperadminNotwegStart)\b"));
        var bl = _quelle.QuelldateienMit("KanbanE.BL", text =>
            Regex.IsMatch(text, @"\bErsetzeSuperadminPasswortAsync\b"));

        Assert.That(host, Is.EquivalentTo(new[] { "Program.cs", Path.Combine("Start", "SuperadminNotwegStart.cs") }));
        Assert.That(bl, Is.EquivalentTo(new[]
        {
            Path.Combine("Benutzer", "IBenutzerRepository.cs"),
            Path.Combine("Benutzer", "NotwegBenutzerRepository.cs"),
            Path.Combine("Benutzer", "Notweg", "SuperadminNotweg.cs")
        }));
    }

    [Test]
    public void R4_keine_Migration_setzt_die_Folge_der_obersten_Plaetze_zurueck()
    {
        var ordner = Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Migrationen");
        var aendertFolge = new Regex(@"\bALTER\s+SEQUENCE\s+(?:\[?dbo\]?\s*\.\s*)?\[?PlatzOben\]?\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var migrationen = Directory.GetFiles(ordner, "*.sql");
        Assert.That(migrationen, Is.Not.Empty);
        Assert.That(migrationen.Where(datei => aendertFolge.IsMatch(File.ReadAllText(datei))), Is.Empty);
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

    [Test]
    public void R5_ein_ordner_ohne_quelltext_wie_testresults_zaehlt_nicht_als_topic()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Quelltext-");
        try
        {
            Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "Start"));
            File.WriteAllText(Path.Combine(wurzel.FullName, "Projekt", "Start", "A.cs"), "class A;");
            Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "TestResults", "guid"));
            File.WriteAllText(Path.Combine(wurzel.FullName, "Projekt", "TestResults", "guid", "coverage.xml"), "<x/>");
            Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "obj"));
            File.WriteAllText(Path.Combine(wurzel.FullName, "Projekt", "obj", "Erzeugt.cs"), "class E;");

            var ordner = Quelltext.Aus(wurzel).ObersteOrdner("Projekt");

            Assert.That(ordner, Is.EqualTo(new[] { "Start" }));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void R6_die_topics_der_bl_haengen_nur_in_eine_richtung_voneinander_ab()
    {
        var verweise = _quelle.Topicverweise("KanbanE.BL");

        Assert.That(GegenseitigeVerweise(verweise), Is.Empty);
    }

    [TestCase("Boards")]
    [TestCase("Benutzer")]
    public void R6_die_komponenten_eines_topics_haengen_nur_in_eine_richtung_voneinander_ab(string topic)
    {
        var verweise = _quelle.Komponentenverweise("KanbanE.BL", topic);

        Assert.That(GegenseitigeVerweise(verweise), Is.Empty);
    }

    private static IEnumerable<string> GegenseitigeVerweise(IReadOnlyDictionary<string, IReadOnlySet<string>> verweise)
    {
        return verweise
            .SelectMany(eintrag => eintrag.Value.Where(ziel => verweise[ziel].Contains(eintrag.Key)).Select(ziel => Paar(eintrag.Key, ziel)))
            .Distinct()
            .OrderBy(paar => paar, StringComparer.Ordinal);
    }

    private static string Paar(string eins, string zwei)
    {
        var istGeordnet = string.CompareOrdinal(eins, zwei) < 0;
        if (istGeordnet)
        {
            return $"{eins} <-> {zwei}";
        }

        return $"{zwei} <-> {eins}";
    }
}
