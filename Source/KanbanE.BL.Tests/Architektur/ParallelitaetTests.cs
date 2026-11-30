using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

public sealed class ParallelitaetTests
{
    [TestCase("KanbanE.AcceptanceTests")]
    [TestCase("KanbanE.BL.IntegrationTests")]
    public void R7a_ParallelitaetUndVorgabeSindAmProjektGesetzt(string projekt)
    {
        var quelle = Quelltext.Finde();
        var fixtures = DateienMitCode(quelle, projekt,
            @"\[\s*assembly\s*:\s*Parallelizable\s*\(\s*ParallelScope\.Fixtures\s*\)\s*\]");
        var grad = DateienMitCode(quelle, projekt,
            @"\[\s*assembly\s*:\s*LevelOfParallelism\s*\(\s*2\s*\)\s*\]");

        Assert.Multiple(() =>
        {
            Assert.That(fixtures, Is.Not.Empty, $"R7a {projekt}/GlobalUsings.cs: Fixtures fehlt.");
            Assert.That(grad, Is.Not.Empty, $"R7a {projekt}/GlobalUsings.cs: Vorgabe 2 fehlt.");
        });
    }

    [TestCase("KanbanE.AcceptanceTests")]
    [TestCase("KanbanE.BL.IntegrationTests")]
    public void R7b_KeinVeraenderlicherStatischerZustand(string projekt)
    {
        var quelle = Quelltext.Finde();
        var ausnahmen = new Dictionary<string, string>
        {
            ["Testumgebung/FreierPort.cs"] = "Die prozessweite Portreservierung ist threadsicher und endet mit der Portfreigabe.",
        };
        var felder = DateienMitCode(quelle, projekt,
            @"(?m)^\s*(?:(?:public|private|internal|protected|new|unsafe)\s+)*static\s+(?:volatile\s+)?(?!\s*readonly\b)[\w.<>?,\[\] ]+\s+\w+\s*(?:=(?!>)|;)");
        var sammlungen = DateienMitCode(quelle, projekt,
            @"\bstatic\s+readonly\s+(?:[\w.]+\.)?(?:(?:I?List|ICollection|I?Dictionary|I?Set|HashSet|Queue|Stack|Concurrent\w+)\s*<|(?:StringBuilder|Random)\s+\w|[\w.]+\[\]\s+\w)");
        var sammlungseigenschaften = DateienMitCode(quelle, projekt,
            @"\bstatic\s+(?:[\w.]+\.)?(?:(?:I?List|ICollection|I?Dictionary|I?Set|HashSet|Queue|Stack|Concurrent\w+)\s*<[\w.<>?,\[\] ]*>|StringBuilder)\s+\w+\s*\{\s*get\s*;");
        var eigenschaften = DateienMitCode(quelle, projekt,
            @"\bstatic\s+[\w.<>?,\[\] ]+\s+\w+\s*\{(?:[^{}]|\{[^{}]*\})*?\b(?:set|init)\s*[;{=]");
        var verstoesse = sammlungen.Where(pfad => projekt != "KanbanE.AcceptanceTests" ||
                                                       !ausnahmen.ContainsKey(Normiere(pfad)));
        var dateien = felder.Concat(eigenschaften).Concat(sammlungseigenschaften).Concat(verstoesse).Distinct();

        Assert.That(dateien, Is.Empty, $"R7b {projekt}: Veränderlicher statischer Zustand.");
    }

    [TestCase("KanbanE.AcceptanceTests")]
    [TestCase("KanbanE.BL.IntegrationTests")]
    public void R7c_ProzessweiteAenderungenLaufenExklusiv(string projekt)
    {
        const string prozessweit = @"\b(?:Environment\.SetEnvironmentVariable\s*\(|Console\.Set(?:Out|Error|In)\s*\(|Directory\.SetCurrentDirectory\s*\(|(?:Environment\.CurrentDirectory|Log\.Logger|CultureInfo\.(?:DefaultThread\w*|Current\w*))\s*=(?!=)|umask\s*\(|SelfLog\.Enable\s*\(|AppContext\.SetSwitch\s*\(|\busing\s+static\s+System\.(?:Console|Environment|IO\.Directory|Globalization\.CultureInfo)\s*;)";
        const string ausschluss = @"\[\s*(?:NUnit\.Framework\.)?NonParallelizable(?:Attribute)?\s*(?:\(\s*\))?\s*\]";
        var quelle = Quelltext.Finde();
        var aufrufe = DateienMitCode(quelle, projekt, prozessweit);
        var exklusiveDateien = DateienMitCode(quelle, projekt, ausschluss).ToHashSet();
        var initializer = DateienMitCode(quelle, projekt, @"\[\s*ModuleInitializer\s*\]");
        var ausnahmen = new Dictionary<string, string>
        {
            ["Treiber/Browserpfad.cs"] = "Der Modulinitialisierer setzt den Browserpfad vor dem ersten Test.",
        };
        var initialisierteAusnahmen = initializer.Where(pfad => projekt == "KanbanE.AcceptanceTests" &&
                                                                      ausnahmen.ContainsKey(Normiere(pfad)));
        var verstoesse = aufrufe.Except(exklusiveDateien).Except(initialisierteAusnahmen);

        Assert.That(verstoesse, Is.Empty, $"R7c {projekt}: Prozessweiter Aufruf ohne Ausschluss.");
    }

    [TestCase("KanbanE.AcceptanceTests")]
    [TestCase("KanbanE.BL.IntegrationTests")]
    public void R7e_ParallelitaetWirdNurAmProjektGesteuert(string projekt)
    {
        const string eigenerGrad = @"\[(?!\s*assembly\s*:)[^\]\r\n]*\bParallelizable(?:Attribute)?\b";
        var quelle = Quelltext.Finde();

        var verstoesse = DateienMitCode(quelle, projekt, eigenerGrad);

        Assert.That(verstoesse, Is.Empty, $"R7e {projekt}: [Parallelizable] unterhalb der Assemblyebene.");
    }

    [TestCase("KanbanE.AcceptanceTests")]
    [TestCase("KanbanE.BL.IntegrationTests")]
    public void R7d_FestePortsAusDemPoolLaufenAufKlassenebeneExklusiv(string projekt)
    {
        const string festerPort = @"\bFreierPort\.Reserviere\s*\(";
        const string klassenausschluss = @"\[\s*(?:NUnit\.Framework\.)?NonParallelizable(?:Attribute)?\s*(?:\(\s*\))?\s*\]\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|sealed|static|abstract|partial)\s+)*class\b";
        var quelle = Quelltext.Finde();
        var aufrufe = DateienMitCode(quelle, projekt, festerPort);
        var exklusiveKlassen = DateienMitCode(quelle, projekt, klassenausschluss).ToHashSet();

        var verstoesse = aufrufe.Except(exklusiveKlassen);

        Assert.That(verstoesse, Is.Empty,
            $"R7d {projekt}: Feste Ports aus dem Pool ohne [NonParallelizable] an der Klasse.");
    }

    private static IReadOnlyList<string> DateienMitCode(Quelltext quelle, string projekt, string muster)
    {
        return quelle.QuelldateienMit(projekt, text => Regex.IsMatch(OhneKommentareUndStrings(text), muster));
    }

    private static string OhneKommentareUndStrings(string text)
    {
        return Regex.Replace(text, "\"\"\"[\\s\\S]*?\"\"\"|@\"(?:\"\"|[^\"])*\"|\"(?:[^\"\\\\]|\\\\.)*\"|//[^\\r\\n]*|/\\*[\\s\\S]*?\\*/", " ");
    }

    private static string Normiere(string pfad)
    {
        return pfad.Replace('\\', '/');
    }
}
