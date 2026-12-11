using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R14 „Die Punktsegmentsperre steht vor allem, was den Pfad liest“ (ADR-0079 Abschnitt 5, R00118 K8): Kestrel löst Punktsegmente vor der Anwendung auf,
// jedes Glied vor der Sperre sähe schon den normalisierten Pfad und würde dem Dot-Ziel eine andere Antwort geben (Orakel) oder es auf den Elternweg lenken.
[TestFixture]
public sealed partial class PunktsegmentsperreReihenfolgeTests
{
    private const string Datei = "Start/Webanwendung.cs";

    private static readonly string[] GliederNachDerSperre =
    [
        "Einrichtungssperre.Setze(", "Herkunftspruefung.Setze(", "app.UseStaticFiles(", "app.UseRouting(", "Anmeldepflicht.Setze("
    ];

    [Test]
    public void R14_die_punktsegmentsperre_steht_in_BindeEndpunkteAn_unmittelbar_nach_dem_fehlerprotokoll_und_vor_allem_anderen()
    {
        var quelle = Quelltext.Finde();
        var quelltext = File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.Web", Datei.Replace('/', Path.DirectorySeparatorChar)));

        var befunde = Befunde(quelltext);

        Assert.That(quelltext, Does.Contain("Punktsegmentsperre.Setze("), "Positivkontrolle: die Regel liest den Bestand");
        Assert.That(befunde, Is.Empty, "Punktsegmentsperre.Setze(app) gehört unmittelbar hinter Fehlerprotokoll.Setze(app), vor Einrichtungssperre, Herkunftspruefung, UseStaticFiles, UseRouting und Anmeldepflicht");
    }

    [Test]
    public void R14_der_bestand_hat_jedes_glied_der_reihenfolge_genau_einmal()
    {
        var quelle = Quelltext.Finde();
        var quelltext = File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.Web", Datei.Replace('/', Path.DirectorySeparatorChar)));
        var code = Quelltextlexer.OhneKommentareUndLiterale(quelltext);

        var anzahlen = GliederNachDerSperre.Append("Fehlerprotokoll.Setze(").Append("Punktsegmentsperre.Setze(")
            .ToDictionary(glied => glied, glied => Regex.Matches(code, Regex.Escape(glied)).Count);

        Assert.That(anzahlen.Values, Has.All.EqualTo(1), string.Join(", ", anzahlen.Select(paar => $"{paar.Key} {paar.Value}x")));
    }

    [TestCase("Fehlerprotokoll.Setze(app);\nPunktsegmentsperre.Setze(app);\nEinrichtungssperre.Setze(app);\nHerkunftspruefung.Setze(app);\napp.UseStaticFiles(o);\napp.UseRouting();\nAnmeldepflicht.Setze(app);", false)]
    [TestCase("Fehlerprotokoll.Setze(app);\nPunktsegmentsperre.Setze(app);\n\n    Einrichtungssperre.Setze(app);\napp.UseRouting();", false)]
    [TestCase("Fehlerprotokoll.Setze(app);\nEinrichtungssperre.Setze(app);\nPunktsegmentsperre.Setze(app);\napp.UseRouting();", true)]
    [TestCase("Fehlerprotokoll.Setze(app);\nApp.UseRouting();\napp.UseRouting();\nPunktsegmentsperre.Setze(app);", true)]
    [TestCase("Fehlerprotokoll.Setze(app);\nHerkunftspruefung.Setze(app);\nPunktsegmentsperre.Setze(app);", true)]
    [TestCase("Fehlerprotokoll.Setze(app);\napp.UseStaticFiles(o);\nPunktsegmentsperre.Setze(app);", true)]
    [TestCase("Fehlerprotokoll.Setze(app);\napp.UseRouting();\nAnmeldepflicht.Setze(app);\nPunktsegmentsperre.Setze(app);", true)]
    [TestCase("Fehlerprotokoll.Setze(app);\nAblageendpunkt.ProtokolliereAbweisung(app);\nPunktsegmentsperre.Setze(app);\napp.UseRouting();", true)]
    [TestCase("Punktsegmentsperre.Setze(app);\nFehlerprotokoll.Setze(app);\napp.UseRouting();", true)]
    [TestCase("Fehlerprotokoll.Setze(app);\napp.UseRouting();", true)]
    [TestCase("// Punktsegmentsperre.Setze(app);\nFehlerprotokoll.Setze(app);\napp.UseRouting();", true)]
    [TestCase("Fehlerprotokoll.Setze(app);\nvar text = \"Punktsegmentsperre.Setze(\";\napp.UseRouting();", true)]
    public void R14_die_pruefung_erkennt_jede_falsche_reihenfolge_und_laesst_die_richtige_zu(string quelltext, bool istVerstoss)
    {
        var befunde = Befunde(quelltext);

        Assert.That(befunde.Count > 0, Is.EqualTo(istVerstoss), string.Join('\n', befunde));
    }

    private static List<string> Befunde(string quelltext)
    {
        var code = Quelltextlexer.OhneKommentareUndLiterale(quelltext);
        var befunde = new List<string>();
        var sperre = Regex.Match(code, @"\bPunktsegmentsperre\s*\.\s*Setze\s*\(\s*app\s*\)\s*;");
        var protokoll = Regex.Match(code, @"\bFehlerprotokoll\s*\.\s*Setze\s*\(\s*app\s*\)\s*;");
        var fehlt = !sperre.Success || !protokoll.Success;
        if (fehlt)
        {
            befunde.Add("Punktsegmentsperre.Setze(app) oder Fehlerprotokoll.Setze(app) fehlt");
            return befunde;
        }

        var dazwischenLiegtNurLeerraum = protokoll.Index + protokoll.Length <= sperre.Index
            && string.IsNullOrWhiteSpace(code[(protokoll.Index + protokoll.Length)..sperre.Index]);
        if (!dazwischenLiegtNurLeerraum)
        {
            befunde.Add($"Zeile {ZeileVon(code, sperre.Index)}: die Sperre steht nicht unmittelbar nach Fehlerprotokoll.Setze(app)");
        }

        foreach (var glied in GliederNachDerSperre)
        {
            var stelle = code.IndexOf(glied, StringComparison.Ordinal);
            var stehtVorDerSperre = stelle >= 0 && stelle < sperre.Index;
            if (stehtVorDerSperre)
            {
                befunde.Add($"Zeile {ZeileVon(code, stelle)}: {glied.TrimEnd('(')} steht vor der Punktsegmentsperre");
            }
        }

        return befunde;
    }

    private static int ZeileVon(string code, int stelle)
    {
        return code[..stelle].Count(zeichen => zeichen == '\n') + 1;
    }
}
