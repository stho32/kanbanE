using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R10 „JSON nur durch die Tür“ (ADR-0052, X00014): ein Weg, der seinen Körper selbst liest, umgeht die Unicode-Prüfung.
[TestFixture]
public sealed partial class JsonleserTests
{
    // Je benannter Leser die Zahl seiner Fundstellen: Ausnahme je Fundstelle, nicht je Datei. Eine zweite Leseform in derselben Datei
    // (etwa neben der Lesestelle in Jsonanfrage.cs) macht R10 rot, auch wenn sie dieselbe Zeile wiederholt.
    private static readonly (string Projekt, string Datei, int Fundstellen, string Grund)[] BenannteLeser =
    [
        ("KanbanE.Web", "Jsonanfrage.cs", 2,
            "die Lesestelle der Wege: liest den Körper begrenzt (Body.ReadAtLeastAsync, bei den Sammelwegen wachsend mit Body.ReadAsync, I0036 F5) und gibt ihn an Jsonkoerper"),
        ("KanbanE.BL", Path.Combine("Fremdtext", "Jsonkoerper.cs"), 4,
            "die Tür selbst: Prüfdurchlauf und Parsen mit denselben Leseoptionen, dazu NeuerLeser für die Zählung der Sammelwege (eine Quelle der Optionen)"),
        ("KanbanE.BL", Path.Combine("Aufgaben", "Sammeln", "Sammelzaehlung.cs"), 1,
            "zählt die Elemente eines Arrays nur als Token; der Interactor ruft vorher Jsonkoerper.IstTextgueltig, die Lesung danach geht durch die Tür (Matrix I0036 D3)"),
        ("KanbanE.Web", "ApiBeschreibung.cs", 1, "liest das eigene OpenAPI-Dokument, keinen Fremdtext"),
        ("KanbanE.BL", Path.Combine("Aufgaben", "Lesen", "Feldjson.cs"), 2, "liest JSON aus der eigenen Datenbank"),
        ("KanbanE.BL", Path.Combine("Boards", "Ansicht", "Kartenmetadatenjson.cs"), 1, "liest ausschließlich SQL-Projektionen per DbDataReader"),
        ("KanbanE.BL", Path.Combine("Benutzerverwaltung", "Verlauf", "Verlaufszusatz.cs"), 1, "liest JSON aus der eigenen Datenbank"),
        ("KanbanE.BL", Path.Combine("Aufgaben", "Verlauf", "Verlaufsdarstellung.cs"), 1, "liest JSON der eigenen Verlaufstabellen (NeuerWert, AlterWert), nie einen Anfragekörper"),
        ("KanbanE.BL", Path.Combine("Boards", "Rechte", "Verwaltung", "Stufeneingabe.cs"), 2,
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
        var funde = new[] { "KanbanE.Web", "KanbanE.BL" }
            .SelectMany(projekt => Lesestellen(quelle, projekt).Select(fund => (Projekt: projekt, Fund: fund)));

        Assert.That(Abseits(funde), Is.Empty, "Körper nur über Jsonanfrage.LiesObjekt bzw. Jsonanfrage.IstTextgueltig lesen; eine Datei hat genau so viele Fundstellen wie benannt");
    }

    [Test]
    public void R10_eine_zweite_Leseform_in_der_Tuer_wird_gemeldet_auch_wenn_ihr_Text_gleich_ist()
    {
        var begrenzt = new Fundstelle("Jsonanfrage.cs", 47, "var gelesen = await anfrage.Body.ReadAtLeastAsync(puffer, puffer.Length);");
        var wachsend = new Fundstelle("Jsonanfrage.cs", 70, "var neu = await anfrage.Body.ReadAsync(puffer.AsMemory(gelesen), ct);");
        var dritte = new Fundstelle("Jsonanfrage.cs", 90, begrenzt.Text);
        var dritteForm = new Fundstelle("Jsonanfrage.cs", 91, "using var dokument = JsonDocument.Parse(inhalt);");

        Assert.That(Abseits([("KanbanE.Web", begrenzt), ("KanbanE.Web", wachsend)]), Is.Empty, "die zwei benannten Lesestellen sind erlaubt");
        Assert.That(Abseits([("KanbanE.Web", begrenzt), ("KanbanE.Web", wachsend), ("KanbanE.Web", dritte)]), Has.Count.EqualTo(3),
            "die gleichlautende dritte Zeile ist keine weitere Ausnahme");
        Assert.That(Abseits([("KanbanE.Web", begrenzt), ("KanbanE.Web", wachsend), ("KanbanE.Web", dritteForm)]), Has.Count.EqualTo(3));
    }

    private static List<string> Abseits(IEnumerable<(string Projekt, Fundstelle Fund)> funde)
    {
        var erlaubt = BenannteLeser.ToDictionary(leser => (leser.Projekt, leser.Datei), leser => leser.Fundstellen);
        return OhneBenannteStreamzugriffe(funde)
            .GroupBy(eintrag => (eintrag.Projekt, eintrag.Fund.Datei))
            .Where(gruppe => gruppe.Count() != erlaubt.GetValueOrDefault(gruppe.Key, 0))
            .SelectMany(gruppe => gruppe)
            .Select(eintrag => $"{eintrag.Projekt}/{eintrag.Fund.Datei}:{eintrag.Fund.Zeile}: {eintrag.Fund.Text}")
            .ToList();
    }

    private static IEnumerable<(string Projekt, Fundstelle Fund)> OhneBenannteStreamzugriffe(IEnumerable<(string Projekt, Fundstelle Fund)> funde)
    {
        var einmalErlaubt = BenannteStreamzugriffe.ToHashSet();
        foreach (var eintrag in funde)
        {
            var istBenannt = einmalErlaubt.Remove((eintrag.Projekt, eintrag.Fund.Datei, eintrag.Fund.Text));
            if (!istBenannt)
            {
                yield return eintrag;
            }
        }
    }

    [Test]
    public void R10_jeder_benannte_Leser_hat_noch_eine_Fundstelle()
    {
        var quelle = Quelltext.Finde();

        var ohneFundstelle = BenannteLeser
            .Where(leser => leser.Fundstellen > 0)
            .Where(leser => Lesestellen(quelle, leser.Projekt).Count(fund => fund.Datei == leser.Datei) != leser.Fundstellen)
            .Select(leser => $"{leser.Projekt}/{leser.Datei} ({leser.Grund})");

        var zeilenOhneFundstelle = BenannteStreamzugriffe
            .Where(zugriff => !Lesestellen(quelle, zugriff.Projekt).Any(fund => fund.Datei == zugriff.Datei && fund.Text == zugriff.Text))
            .Select(zugriff => $"{zugriff.Projekt}/{zugriff.Datei}: {zugriff.Text}");

        Assert.That(ohneFundstelle.Concat(zeilenOhneFundstelle), Is.Empty, "eine Ausnahme ohne Fundstelle gehört aus der Liste");
    }

    // Textfeld fängt kein Ersatzzeichen mehr ab (B0765): es bekommt sein Dokument nur hinter der Tür.
    [Test]
    public void R10_jede_Datei_die_Textfeld_ruft_holt_ihr_Dokument_aus_Jsonanfrage_LiesObjekt()
    {
        var quelle = Quelltext.Finde();

        var ohneTuer = quelle.DateienMitText("KanbanE.Web", "Jsonanfrage.Textfeld(")
            .Where(datei => !HoltDokumentHinterDerTuer(File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.Web", datei))))
            .ToList();

        Assert.That(quelle.DateienMitText("KanbanE.Web", "Jsonanfrage.Textfeld("), Is.Not.Empty, "Positivkontrolle: es gibt Aufrufer");
        Assert.That(ohneTuer, Is.Empty);
    }

    // Zwei Türen, dieselbe Zusage (gültiges Unicode): die zweite lässt nur das Feld `zeitpunkt` durch, damit Anlegen und Bewegen es lesen können (ADR-0074).
    private static bool HoltDokumentHinterDerTuer(string quelltext) =>
        quelltext.Contains("Jsonanfrage.LiesObjekt(", StringComparison.Ordinal) || quelltext.Contains("Jsonanfrage.LiesObjektMitNachtrag(", StringComparison.Ordinal);

    // Eine Kommentarzeile liest nichts: sie zählt nicht als Fundstelle.
    private static IEnumerable<Fundstelle> Lesestellen(Quelltext quelle, string projekt) =>
        quelle.Fundstellen(projekt, Koerperleser()).Where(fund => !fund.Text.StartsWith("//", StringComparison.Ordinal));

    [TestCase("using var dokument = JsonDocument.Parse(inhalt);")]
    [TestCase("var dokument = await JsonDocument.ParseAsync(kontext.Request.Body);")]
    [TestCase("var element = JsonElement.ParseValue(ref leser);")]
    [TestCase("var dokument = JsonDocument.ParseValue(ref leser);")]
    [TestCase("var knoten = JsonNode.Parse(text);")]
    [TestCase("var leser = new Utf8JsonReader(bytes);")]
    [TestCase("Utf8JsonReader leser = new(inhalt);")]
    [TestCase("var leser = new System.Text.Json.Utf8JsonReader(bytes);")]
    [TestCase("var objekt = JsonObject.Parse(text);")]
    [TestCase("var liste = JsonArray.Parse(text);")]
    [TestCase("var wert = JsonValue.Parse(text);")]
    [TestCase("using var dokument = JsonDocument.Parse(inhalt);\n")]
    [TestCase("var strom = anfrage.Body;")]
    [TestCase("var weg = kontext.Features.Get<IRequestBodyPipeFeature>();")]
    [TestCase("using L = System.Text.Json.Utf8JsonReader;")]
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
        \bJsonDocument\s*\.\s*Parse(?:Async|Value)?\b|\bJsonElement\s*\.\s*ParseValue\b|\bJson(?:Node|Object|Array|Value)\s*\.\s*Parse\b|\bUtf8JsonReader\b|\bJsonSerializer\s*\.\s*Deserialize\w*|\bReadFromJsonAsync\b|\bRequest\s*\.\s*(?:Body|Form)\b|\.\s*Body\s*\.\s*(?:Read|CopyTo)\w*|\bBodyReader\b|\b(?:anfrage|request)\s*\.\s*Body\b|\bIRequestBodyPipeFeature\b|\bReadFormAsync\b|\[\s*FromBody\b
        """, RegexOptions.CultureInvariant)]
    private static partial Regex Koerperleser();
}
