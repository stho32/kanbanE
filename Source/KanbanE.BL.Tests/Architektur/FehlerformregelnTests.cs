using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R13 „Keine fremde Fehlerform“ (ADR-0073, X00004, R00112 K7): unter /api gibt es eine Fehlerform, {fehler}, und einen Erzeugungsort,
// Abweisung.Merke. Ein Weg, der Problem Details, 422, einen Statuscode ohne Körper oder eine eigene Form schreibt, bräche sie still.
[TestFixture]
public sealed partial class FehlerformregelnTests
{
    private const string Projekt = "KanbanE.Web";

    private static readonly string[] OrteDerFehlerantwort =
    [
        Path.Combine("Protokoll", "Abweisung.cs"),
        "Fehlerprotokoll.cs"
    ];

    [Test]
    public void R13_kein_Weg_in_KanbanE_Web_schreibt_eine_fremde_Fehlerform()
    {
        var quelle = Quelltext.Finde();
        var dateien = quelle.QuelldateienMit(Projekt, _ => true);

        var befunde = dateien.SelectMany(datei => Befunde(datei, File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, Projekt, datei))));

        Assert.That(dateien, Has.Count.GreaterThan(50), "Positivkontrolle: die Regel liest den Bestand");
        Assert.That(befunde, Is.Empty, "Fehler nur als {fehler} über Abweisung.Merke antworten; new Fehlerantwort( steht nur in Abweisung.cs und Fehlerprotokoll.cs");
    }

    [Test]
    public void R13_die_beiden_Orte_der_Fehlerantwort_haben_noch_eine_Fundstelle()
    {
        var quelle = Quelltext.Finde();

        var ohneFundstelle = OrteDerFehlerantwort
            .Where(ort => !File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, Projekt, ort)).Contains("new Fehlerantwort(", StringComparison.Ordinal));

        Assert.That(ohneFundstelle, Is.Empty, "eine Ausnahme ohne Fundstelle gehört aus der Liste");
    }

    [TestCase("return Results.Problem(\"x\");")]
    [TestCase("return Results.ValidationProblem(fehler);")]
    [TestCase("return Results.UnprocessableEntity(new { a = 1 });")]
    [TestCase("return Results.StatusCode(422);")]
    [TestCase("return TypedResults.BadRequest();")]
    [TestCase("var antwort = new ProblemDetails();")]
    [TestCase("builder.Services.AddProblemDetails();")]
    [TestCase("app.UseExceptionHandler(\"/fehler\");")]
    [TestCase("app.UseStatusCodePages();")]
    [TestCase("app.UseDeveloperExceptionPage();")]
    [TestCase("return Results.Json(new Fehlerantwort(\"x\"), statusCode: 400);")]
    [TestCase("return Results.Json(new { fehler = grund }, statusCode: 400);")]
    [TestCase("return Results.BadRequest(new { fehler = grund });")]
    [TestCase("return Results.Text(\"Fehler\", statusCode: 400);")]
    [TestCase("return Results.Content(\"Fehler\");")]
    [TestCase("return Results . StatusCode ( 500 );")]
    public void R13_die_Pruefung_erkennt_eine_fremde_Fehlerform_in_einem_Endpunkt(string zeile)
    {
        var befunde = Befunde(Path.Combine("Boards", "Probeendpunkt.cs"), zeile);

        Assert.That(befunde, Has.Count.EqualTo(1));
        Assert.That(befunde[0], Does.StartWith(Path.Combine("Boards", "Probeendpunkt.cs") + ":1:"));
    }

    [TestCase("Protokoll/Abweisung.cs")]
    [TestCase("Fehlerprotokoll.cs")]
    public void R13_die_Pruefung_laesst_new_Fehlerantwort_an_den_benannten_Orten_zu(string ort)
    {
        var befunde = Befunde(ort.Replace('/', Path.DirectorySeparatorChar), "return new Fehlerantwort(grund);");

        Assert.That(befunde, Is.Empty);
    }

    [TestCase("// return Results.Problem(\"x\");")]
    [TestCase("/* return Results.UnprocessableEntity(1); */")]
    [TestCase("var text = \"Results.StatusCode(422) und new Fehlerantwort(\";")]
    [TestCase("var text = $\"UseDeveloperExceptionPage {1}\";")]
    [TestCase("return Results.Json(Abweisung.Merke(kontext, grund), statusCode: 400);")]
    [TestCase("return Results.Ok(new { id = 1 });")]
    [TestCase("kontext.Response.StatusCode = StatusCodes.Status404NotFound;")]
    public void R13_die_Pruefung_laesst_Kommentare_Zeichenketten_und_die_Tuer_zu(string zeile)
    {
        var befunde = Befunde(Path.Combine("Boards", "Probeendpunkt.cs"), zeile);

        Assert.That(befunde, Is.Empty);
    }

    [Test]
    public void R13_der_Befund_nennt_die_Zeile_der_Datei()
    {
        var quelltext = "class A\n{\n    void B()\n    {\n        var x = Results.UnprocessableEntity(1);\n    }\n}";

        var befunde = Befunde(Path.Combine("Boards", "Probeendpunkt.cs"), quelltext);

        Assert.That(befunde, Has.Count.EqualTo(1));
        Assert.That(befunde[0], Does.StartWith(Path.Combine("Boards", "Probeendpunkt.cs") + ":5:"));
    }

    private static List<string> Befunde(string datei, string quelltext)
    {
        var code = Quelltextlexer.OhneKommentareUndLiterale(quelltext);
        var zeilen = code.Split('\n');
        var darfFehlerantwortBauen = OrteDerFehlerantwort.Contains(datei);
        var befunde = new List<string>();
        for (var index = 0; index < zeilen.Length; index++)
        {
            var istFremdeForm = FremdeFehlerform().IsMatch(zeilen[index]);
            var istUnerlaubteFehlerantwort = !darfFehlerantwortBauen && NeueFehlerantwort().IsMatch(zeilen[index]);
            if (istFremdeForm || istUnerlaubteFehlerantwort)
            {
                befunde.Add($"{datei}:{index + 1}: {zeilen[index].Trim()}");
            }
        }

        return befunde;
    }

    [GeneratedRegex("""
        \bResults\s*\.\s*(?:Problem|ValidationProblem|UnprocessableEntity|StatusCode|Text|Content)\b|\bTypedResults\b|\bProblemDetails\b|\bAddProblemDetails\b|\bUseExceptionHandler\b|\bUseStatusCodePages\b|\bUseDeveloperExceptionPage\b|\bResults\s*\.\s*(?:Json|BadRequest|NotFound|Conflict|Unauthorized)\s*\(\s*new\s*\{
        """, RegexOptions.CultureInvariant)]
    private static partial Regex FremdeFehlerform();

    [GeneratedRegex(@"\bnew\s+Fehlerantwort\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex NeueFehlerantwort();
}
