using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R10 „JSON nur durch die Tür“ (ADR-0052, X00014): ein Weg, der seinen Körper selbst liest, umgeht die Unicode-Prüfung.
[TestFixture]
public sealed partial class JsonleserTests
{
    private static readonly (string Projekt, string Datei, string Grund)[] BenannteLeser =
    [
        ("KanbanE.Web", "Jsonanfrage.cs", "die Tür der Wege: liest den Körper begrenzt und gibt ihn an Jsonkoerper"),
        ("KanbanE.BL", Path.Combine("Fremdtext", "Jsonkoerper.cs"), "die Tür selbst: Prüfdurchlauf und Parsen mit denselben Leseoptionen"),
        ("KanbanE.Web", "ApiBeschreibung.cs", "liest das eigene OpenAPI-Dokument, keinen Fremdtext"),
        ("KanbanE.BL", Path.Combine("Aufgaben", "Lesen", "Feldjson.cs"), "liest JSON aus der eigenen Datenbank"),
        ("KanbanE.BL", Path.Combine("Boards", "Ansicht", "Kartenmetadatenjson.cs"), "liest ausschließlich SQL-Projektionen per DbDataReader"),
        ("KanbanE.BL", Path.Combine("Benutzerverwaltung", "Verlauf", "Verlaufszusatz.cs"), "liest JSON aus der eigenen Datenbank"),
        ("KanbanE.BL", Path.Combine("Boards", "Rechte", "Verwaltung", "Stufeneingabe.cs"),
            "eigener Utf8JsonReader; der Rechte-Endpunkt ruft vorher Jsonanfrage.IstTextgueltig")
    ];

    // Nur diese beiden Zeilen: der Anfragekontext reicht den Körper unverändert durch und zählt die Bytes für das Feld koerper_gelesen, deutet ihn nie.
    // Jede weitere Körperstelle in derselben Datei fiele auf.
    private static readonly (string Projekt, string Datei, string Text)[] BenannteStreamzugriffe =
    [
        ("KanbanE.Web", Path.Combine("Protokoll", "Anfragekontext.cs"), "var koerper = new Koerperzaehler(kontext.Request.Body);"),
        ("KanbanE.Web", Path.Combine("Protokoll", "Anfragekontext.cs"), "kontext.Request.Body = koerper;")
    ];

    [Test]
    public void R10_einen_JSON_Koerper_lesen_nur_die_Tuer_und_die_benannten_Leser_eigener_Dokumente()
    {
        var quelle = Quelltext.Finde();
        var benannt = BenannteLeser.Select(leser => (leser.Projekt, leser.Datei)).ToHashSet();

        var abseits = new[] { "KanbanE.Web", "KanbanE.BL" }
            .SelectMany(projekt => quelle.Fundstellen(projekt, Koerperleser()).Select(fund => (Projekt: projekt, Fund: fund)))
            .Where(eintrag => !benannt.Contains((eintrag.Projekt, eintrag.Fund.Datei)))
            .Where(eintrag => !BenannteStreamzugriffe.Contains((eintrag.Projekt, eintrag.Fund.Datei, eintrag.Fund.Text)))
            .Select(eintrag => $"{eintrag.Projekt}/{eintrag.Fund.Datei}:{eintrag.Fund.Zeile}: {eintrag.Fund.Text}");

        Assert.That(abseits, Is.Empty, "Körper nur über Jsonanfrage.LiesObjekt bzw. Jsonanfrage.IstTextgueltig lesen");
    }

    [Test]
    public void R10_jeder_benannte_Leser_hat_noch_eine_Fundstelle()
    {
        var quelle = Quelltext.Finde();

        var ohneFundstelle = BenannteLeser
            .Where(leser => !quelle.Fundstellen(leser.Projekt, Koerperleser()).Any(fund => fund.Datei == leser.Datei))
            .Select(leser => $"{leser.Projekt}/{leser.Datei} ({leser.Grund})");

        var zeilenOhneFundstelle = BenannteStreamzugriffe
            .Where(zugriff => !quelle.Fundstellen(zugriff.Projekt, Koerperleser()).Any(fund => fund.Datei == zugriff.Datei && fund.Text == zugriff.Text))
            .Select(zugriff => $"{zugriff.Projekt}/{zugriff.Datei}: {zugriff.Text}");

        Assert.That(ohneFundstelle.Concat(zeilenOhneFundstelle), Is.Empty, "eine Ausnahme ohne Fundstelle gehört aus der Liste");
    }

    [TestCase("using var dokument = JsonDocument.Parse(inhalt);")]
    [TestCase("var dokument = await JsonDocument.ParseAsync(kontext.Request.Body);")]
    [TestCase("var element = JsonElement.ParseValue(ref leser);")]
    [TestCase("var dokument = JsonDocument.ParseValue(ref leser);")]
    [TestCase("var knoten = JsonNode.Parse(text);")]
    [TestCase("var leser = new Utf8JsonReader(bytes);")]
    [TestCase("var eingabe = JsonSerializer.Deserialize<Eingabe>(bytes);")]
    [TestCase("var eingabe = await JsonSerializer.DeserializeAsync<Eingabe>(strom);")]
    [TestCase("var eingabe = await kontext.Request.ReadFromJsonAsync<Eingabe>();")]
    [TestCase("using var strom = new StreamReader(kontext.Request.Body);")]
    [TestCase("var gelesen = await anfrage.Body.ReadAsync(puffer);")]
    [TestCase("var ergebnis = await kontext.Request.BodyReader.ReadAsync();")]
    [TestCase("var formular = await kontext.Request.ReadFormAsync();")]
    [TestCase("var feld = kontext.Request.Form[\"name\"];")]
    [TestCase("app.MapPost(\"/api/x\", ([FromBody] Eingabe eingabe) => Results.Ok());")]
    public void R10_die_Pruefung_erkennt_einen_eigenen_Koerperleser(string zeile)
    {
        Assert.That(Koerperleser().IsMatch(zeile), Is.True);
    }

    [TestCase("await kontext.Response.Body.WriteAsync(_inhalt, kontext.RequestAborted);")]
    [TestCase("await antwort.Body.FlushAsync(ct);")]
    [TestCase("using var dokument = Jsonanfrage.LiesObjekt(inhalt);")]
    [TestCase("var text = JsonSerializer.Serialize(antwort);")]
    public void R10_die_Pruefung_laesst_Schreiben_und_die_Tuer_zu(string zeile)
    {
        Assert.That(Koerperleser().IsMatch(zeile), Is.False);
    }

    [GeneratedRegex("""
        \bJsonDocument\s*\.\s*Parse(?:Async|Value)?\b|\bJsonElement\s*\.\s*ParseValue\b|\bJsonNode\s*\.\s*Parse\b|\bnew\s+Utf8JsonReader\b|\bJsonSerializer\s*\.\s*Deserialize\w*|\bReadFromJsonAsync\b|\bRequest\s*\.\s*(?:Body|Form)\b|\.\s*Body\s*\.\s*(?:Read|CopyTo)\w*|\bBodyReader\b|\bReadFormAsync\b|\[\s*FromBody\b
        """, RegexOptions.CultureInvariant)]
    private static partial Regex Koerperleser();
}
