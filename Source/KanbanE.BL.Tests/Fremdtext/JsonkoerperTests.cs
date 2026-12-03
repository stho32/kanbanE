using System.Text;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Tests.Fremdtext;

// Angriffsmatrix I0207, Linie L1: die Tür urteilt nur über die Bytes des Körpers.
[TestFixture]
public sealed class JsonkoerperTests
{
    private static readonly object[] UngueltigeTexte =
    [
        new object[] { "A1 hoher Teil allein", Text("\\ud800") },
        new object[] { "A1 hoher Teil des Emoji allein", Text("\\ud83d") },
        new object[] { "A2 niedriger Teil allein", Text("\\udc00") },
        new object[] { "A2 niedriger Teil des Emoji allein", Text("\\ude00") },
        new object[] { "A3 vertauschtes Paar", Text("\\ude00\\ud83d") },
        new object[] { "A4 hoher Teil vor Nicht-Surrogat", Text("\\ud83dA") },
        new object[] { "A4 hoher Teil am Ende", Text("a\\ud83d") },
        new object[] { "A5 escaped hoher Teil und rohe CESU-Hälfte", Verbinde(Text("\\ud83d"), Roh("ED B8 80")) },
        new object[] { "A6 roh Surrogat als UTF-8", Roh("ED A0 80") },
        new object[] { "A7 roh CESU-8-Paar", Roh("ED A0 BD ED B8 80") },
        new object[] { "A8 überlang zwei Bytes", Roh("C0 AF") },
        new object[] { "A8 überlang drei Bytes", Roh("E0 80 AF") },
        new object[] { "A9 abgeschnittenes Emoji", Roh("F0 9F 98") },
        new object[] { "A10 einzelnes FF", Roh("FF") },
        new object[] { "A10 über U+10FFFF", Roh("F4 90 80 80") },
        new object[] { "escaped Surrogat zwischen Text", Text("x\\ud83dy") }
    ];

    private static readonly object[] GueltigeTexte =
    [
        new object[] { "Emoji und Umlaut escaped", Text("\\ud83d\\ude00 \\u00c4") },
        new object[] { "Emoji und Umlaut roh", Text("\U0001F600 Ä") },
        new object[] { "G1 Emoji roh als Bytes", Roh("F0 9F 98 80") },
        new object[] { "G2 NFD", Text("e\u0301") },
        new object[] { "G3 zwei Kombinationszeichen", Text("a\u0308\u0301") },
        new object[] { "G4 Beschreibung NFD mit Emoji", Text("e\u0301 \U0001F600") },
        new object[] { "G5 Nichtzeichen roh", Text("a\uffff") },
        new object[] { "G5 Nichtzeichen escaped", Text("a\\uffff\\ufdd0\\ud83f\\udffe") },
        new object[] { "G6 Emoji-Folge mit ZWJ und Variationsselektor", Text("\U0001F468\u200d\U0001F469\u200d\U0001F467 \u2764\ufe0f") },
        new object[] { "Nullzeichen ist gültiges Unicode", Text("a\\u0000") },
        new object[] { "leerer Text", Text("") }
    ];

    [TestCaseSource(nameof(UngueltigeTexte))]
    public void Wenn_ein_Wert_kein_gueltiges_Unicode_ist_dann_ist_der_Koerper_kein_Text(string fall, byte[] text)
    {
        var koerper = Verbinde(Text("{\"t\":\""), text, Text("\"}"));

        Assert.That(Jsonkoerper.IstTextgueltig(koerper), Is.False, fall);
        Assert.That(Jsonkoerper.LiesObjekt(koerper), Is.Null, fall);
    }

    [TestCaseSource(nameof(UngueltigeTexte))]
    public void Wenn_ein_Feldname_kein_gueltiges_Unicode_ist_dann_ist_der_Koerper_kein_Text(string fall, byte[] text)
    {
        var koerper = Verbinde(Text("{\""), text, Text("\":1,\"t\":\"a\"}"));

        Assert.That(Jsonkoerper.IstTextgueltig(koerper), Is.False, fall);
        Assert.That(Jsonkoerper.LiesObjekt(koerper), Is.Null, fall);
    }

    [TestCaseSource(nameof(GueltigeTexte))]
    public void Wenn_Wert_und_Feldname_gueltiges_Unicode_sind_dann_liest_die_Tuer_das_Objekt(string fall, byte[] text)
    {
        var alsWert = Verbinde(Text("{\"t\":\""), text, Text("\"}"));
        var alsName = Verbinde(Text("{\""), text, Text("\":1,\"t\":\"a\"}"));

        using var wert = Jsonkoerper.LiesObjekt(alsWert);
        using var name = Jsonkoerper.LiesObjekt(alsName);

        Assert.That(wert?.RootElement.GetProperty("t").GetString(), Is.EqualTo(Encoding.UTF8.GetString(Entmaskiert(text))), fall);
        Assert.That(name?.RootElement.EnumerateObject().First().Name, Is.EqualTo(Encoding.UTF8.GetString(Entmaskiert(text))), fall);
    }

    [TestCase("Surrogat in einem Feld, das kein Weg liest", "{\"titel\":\"t\",\"x\":\"\\ud800\"}")]
    [TestCase("Surrogat im Listeneintrag", "{\"titel\":\"t\",\"zustaendige\":[\"mi\\ud800\"]}")]
    [TestCase("Surrogat im Namen vor den gesuchten Feldern", "{\"\\ud83d\":\"a\",\"x\":1}")]
    [TestCase("Doppelfeld, ungültige Fassung zuerst", "{\"titel\":\"\\ud800\",\"titel\":\"t\"}")]
    [TestCase("Surrogat im Namen und Nullzeichen im Wert", "{\"\\ud83d\":1,\"titel\":\"a\\u0000\"}")]
    [TestCase("A11 ungültiges Byte außerhalb einer Zeichenkette", "{\"t\":\"a\"\u00ff}")]
    [TestCase("C3 Kommentar", "{\"titel\":\"t\" /* \\ud800 */}")]
    [TestCase("C3 Komma am Ende", "{\"titel\":\"t\",}")]
    [TestCase("C5 Wurzel ist eine Liste", "[\"\\ud800\"]")]
    [TestCase("C5 Wurzel ist ein Text", "\"\\ud800\"")]
    [TestCase("Wurzel ist eine gültige Liste", "[\"a\"]")]
    [TestCase("Wurzel ist eine Zahl", "1")]
    [TestCase("leerer Körper", "")]
    public void Wenn_der_Koerper_an_irgendeiner_Stelle_kein_Text_ist_dann_liest_die_Tuer_kein_Objekt(string fall, string koerper)
    {
        var bytes = Latin1OderUtf8(koerper);

        Assert.That(Jsonkoerper.LiesObjekt(bytes), Is.Null, fall);
    }

    [Test]
    public void Wenn_ein_Surrogat_tief_verschachtelt_in_einem_ungelesenen_Feld_steht_dann_ist_der_Koerper_kein_Text()
    {
        var tief = Verschachtelt(60, "[\"\\ud800\"]");

        Assert.That(Jsonkoerper.IstTextgueltig(Text("{\"titel\":\"t\",\"x\":" + tief + "}")), Is.False);
        Assert.That(Jsonkoerper.IstTextgueltig(Text("{\"titel\":\"t\",\"x\":" + Verschachtelt(60, "[\"a\"]") + "}")), Is.True);
    }

    [Test]
    public void Wenn_der_Koerper_genau_64_tief_ist_dann_liest_die_Tuer_ihn_und_bei_65_nicht()
    {
        var tiefe64 = Text("{\"x\":" + Verschachtelt(63, "[\"a\"]") + "}");
        var tiefe65 = Text("{\"x\":" + Verschachtelt(64, "[\"a\"]") + "}");

        using var gelesen = Jsonkoerper.LiesObjekt(tiefe64);

        Assert.That(gelesen, Is.Not.Null, "C1 Tiefe 64");
        Assert.That(Jsonkoerper.IstTextgueltig(tiefe64), Is.True, "C1 Tiefe 64");
        Assert.That(Jsonkoerper.LiesObjekt(tiefe65), Is.Null, "C2 Tiefe 65");
        Assert.That(Jsonkoerper.IstTextgueltig(tiefe65), Is.False, "C2 Tiefe 65");
    }

    [Test]
    public void Wenn_der_Koerper_mit_einer_UTF8_BOM_beginnt_dann_liest_die_Tuer_kein_Objekt()
    {
        var mitBom = Verbinde(Roh("EF BB BF"), Text("{\"titel\":\"t\"}"));

        Assert.That(Jsonkoerper.LiesObjekt(mitBom), Is.Null);
    }

    [TestCase(1)]
    [TestCase(10)]
    [TestCase(30)]
    public void Wenn_die_Tuer_ein_Objekt_liest_dann_prueft_sie_den_Text_genau_einmal(int felder)
    {
        var koerper = Text("{" + string.Join(",", Enumerable.Range(1, felder).Select(nummer => $"\"f{nummer}\":\"w{nummer}\"")) + "}");
        var pruefungen = 0;

        using var dokument = Jsonkoerper.LiesObjekt(koerper, inhalt =>
        {
            pruefungen++;
            return Jsonkoerper.IstTextgueltig(inhalt);
        });
        _ = dokument?.RootElement.EnumerateObject().Select(feld => feld.Value.GetString()).ToList();

        Assert.That(dokument, Is.Not.Null);
        Assert.That(pruefungen, Is.EqualTo(1));
    }

    private static string Verschachtelt(int tiefe, string innen) =>
        string.Concat(Enumerable.Repeat("[", tiefe - 1)) + innen + string.Concat(Enumerable.Repeat("]", tiefe - 1));

    private static byte[] Text(string text) => Encoding.UTF8.GetBytes(text);

    private static byte[] Roh(string hex) => Convert.FromHexString(hex.Replace(" ", "", StringComparison.Ordinal));

    private static byte[] Verbinde(params byte[][] teile) => teile.SelectMany(teil => teil).ToArray();

    // Ein Zeichen über U+00FF steht nur im Testnamen; U+00FF selbst steht für das rohe Byte FF.
    private static byte[] Latin1OderUtf8(string koerper)
    {
        var hatRohesFF = koerper.Contains('\u00ff', StringComparison.Ordinal);
        if (hatRohesFF)
        {
            return Encoding.Latin1.GetBytes(koerper);
        }

        return Text(koerper);
    }

    private static byte[] Entmaskiert(byte[] text)
    {
        using var dokument = System.Text.Json.JsonDocument.Parse(Verbinde(Text("\""), text, Text("\"")));
        var entmaskiert = dokument.RootElement.GetString();
        Assert.That(entmaskiert, Is.Not.Null);
        return Text(entmaskiert!);
    }
}
