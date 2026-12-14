using System.Text;
using KanbanE.BL.Aufgaben.Commits;

namespace KanbanE.BL.Tests.Aufgaben.Commits;

// B1399 (R00138, Angriffsmatrix I0122 J1–J7, E1): der Körper trägt genau ein Feld `commits`, eine Liste von 1 bis 500 Zeichenketten.
[TestFixture]
public sealed class CommitanfrageTests
{
    private static Commitlesung Lies(string json) => Commitanfrage.Lies(Encoding.UTF8.GetBytes(json));

    private static string Liste(int anzahl) =>
        "{\"commits\":[" + string.Join(",", Enumerable.Range(0, anzahl).Select(nummer => $"\"kd:{nummer:x7}\"")) + "]}";

    [Test]
    public void Wenn_der_Koerper_ein_Element_nennt_dann_ist_es_die_Liste_in_Aufrufreihenfolge()
    {
        var gelesen = Lies("{\"commits\":[\"kd:3f2a9c1\",\"gw:9c6b91f\"]}");

        Assert.That(gelesen, Is.TypeOf<Commitlesung.Gelesen>());
        Assert.That(((Commitlesung.Gelesen)gelesen).Verweise, Is.EqualTo(new[] { new Commitverweis("kd", "3f2a9c1"), new Commitverweis("gw", "9c6b91f") }));
    }

    [Test]
    public void Wenn_der_Koerper_genau_500_Elemente_nennt_dann_sind_alle_gelesen_und_501_sind_zu_viele()
    {
        var gelesen = (Commitlesung.Gelesen)Lies(Liste(500));

        Assert.That(gelesen.Verweise, Has.Count.EqualTo(500));
        Assert.That(gelesen.Verweise[499].Hash, Is.EqualTo($"{499:x7}"));
        Assert.That(Lies(Liste(501)), Is.TypeOf<Commitlesung.ZuViele>());
    }

    public static IEnumerable<string> Formfehler()
    {
        yield return "";
        yield return "{}";
        yield return "null";
        yield return "[\"kd:3f2a9c1\"]";
        yield return "\"kd:3f2a9c1\"";
        yield return "1";
        yield return "{\"commits\":null}";
        yield return "{\"commits\":\"kd:3f2a9c1\"}";
        yield return "{\"commits\":{}}";
        yield return "{\"commits\":{\"0\":\"kd:3f2a9c1\"}}";
        yield return "{\"commits\":[1]}";
        yield return "{\"commits\":[null]}";
        yield return "{\"commits\":[true]}";
        yield return "{\"commits\":[[\"kd:3f2a9c1\"]]}";
        yield return "{\"commits\":[{\"kd\":\"3f2a9c1\"}]}";
        yield return "{\"commits\":[1e999]}";
        yield return "{\"commits\":[\"kd:3f2a9c1\",1]}";
        yield return "{\"commits\":[1,\"kd:3f2a9c1\"]}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"commits\":[\"kd:3f2a9c1\"]}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"commits\":[\"gw:9c6b91f\"]}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"version\":1}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"nr\":1}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"anwendungId\":1}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"wer\":\"entw\"}";
        yield return "{\"Commits\":[\"kd:3f2a9c1\"]}";
        yield return "{\"COMMITS\":[\"kd:3f2a9c1\"]}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"zeitpunkt\":\"2026-12-14T00:00:00Z\"}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"Zeitpunkt\":1}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"ZEITPUNKT\":null}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"] /* x */}";
        yield return "{\"commits\":[\"kd:3f2a9c1\",]}";
        yield return "{'commits':['kd:3f2a9c1']}";
        yield return "{\"commits\":[NaN]}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"]} Müll";
        yield return "{\"commits\":[\"kd:3f2a9c1\\ud800\"]}";
        yield return "{\"\\ud83d\":1,\"commits\":[\"kd:3f2a9c1\"]}";
        yield return "{\"commits\":[\"kd:3f2a9c1\"],\"x\":\"\\ude00\"}";
        yield return string.Concat(Enumerable.Repeat("[", 65)) + string.Concat(Enumerable.Repeat("]", 65));
    }

    [TestCaseSource(nameof(Formfehler))]
    public void Wenn_der_Koerper_keine_Lesart_hat_dann_ist_die_Anfrage_ungueltig(string json)
    {
        Assert.That(Lies(json), Is.TypeOf<Commitlesung.AnfrageUngueltig>());
    }

    [Test]
    public void Wenn_die_Bytes_kein_gueltiges_Unicode_sind_dann_ist_die_Anfrage_ungueltig_und_nie_eine_Ausnahme()
    {
        byte[][] bytes =
        [
            [0xEF, 0xBB, 0xBF, (byte)'{', (byte)'}'], [0x7B, 0x22, 0x63, 0x22, 0x3A, 0x22, 0xED, 0xA0, 0x80, 0x22, 0x7D],
            [0x7B, 0x22, 0x63, 0x22, 0x3A, 0x22, 0xC0, 0xAF, 0x22, 0x7D], [0xFF], [0x7B, 0x22, 0x63, 0x22, 0x3A, 0x22, 0xF0, 0x9F, 0x98],
            [0x7B, 0x22, 0x63, 0x22, 0x3A, 0x22, 0xF4, 0x90, 0x80, 0x80, 0x22, 0x7D]
        ];

        foreach (var eintrag in bytes)
        {
            Assert.That(Commitanfrage.Lies(eintrag), Is.TypeOf<Commitlesung.AnfrageUngueltig>());
        }
    }

    [Test]
    public void Wenn_die_Liste_leer_ist_dann_sind_die_Commits_ungueltig()
    {
        Assert.That(Lies("{\"commits\":[]}"), Is.TypeOf<Commitlesung.CommitsUngueltig>());
    }

    [TestCase(1)]
    [TestCase(250)]
    [TestCase(500)]
    public void Wenn_ein_Element_an_beliebiger_Stelle_die_Form_verletzt_dann_sind_die_Commits_ungueltig(int stelle)
    {
        var elemente = Enumerable.Range(1, 500).Select(nummer => nummer == stelle ? "\"kd:3F2A9C1\"" : $"\"kd:{nummer:x7}\"");

        var gelesen = Lies("{\"commits\":[" + string.Join(",", elemente) + "]}");

        Assert.That(gelesen, Is.TypeOf<Commitlesung.CommitsUngueltig>());
    }

    [TestCase(1)]
    [TestCase(250)]
    [TestCase(500)]
    public void Wenn_ein_Element_an_beliebiger_Stelle_keine_Zeichenkette_ist_dann_ist_die_Anfrage_ungueltig(int stelle)
    {
        var elemente = Enumerable.Range(1, 500).Select(nummer => nummer == stelle ? "1" : $"\"kd:{nummer:x7}\"");

        Assert.That(Lies("{\"commits\":[" + string.Join(",", elemente) + "]}"), Is.TypeOf<Commitlesung.AnfrageUngueltig>());
    }

    [Test]
    public void Wenn_501_Elemente_eines_ungueltig_sind_dann_zaehlt_die_billigste_Pruefung_zuerst()
    {
        var elemente = Enumerable.Range(0, 501).Select(nummer => nummer == 7 ? "\"KD\"" : $"\"kd:{nummer:x7}\"");

        Assert.That(Lies("{\"commits\":[" + string.Join(",", elemente) + "]}"), Is.TypeOf<Commitlesung.ZuViele>());
    }

    [Test]
    public void Wenn_Elemente_sehr_lang_oder_sehr_zahlreich_sind_dann_ist_die_Arbeit_klein_und_die_Antwort_ungueltig()
    {
        var langes = "{\"commits\":[\"kd:" + new string('a', 60000) + "\"]}";
        var viele = "{\"commits\":[" + string.Join(",", Enumerable.Repeat("1", 21000)) + "]}";
        var leere = "{\"commits\":[" + string.Join(",", Enumerable.Repeat("\"\"", 20000)) + "]}";

        Assert.That(Lies(langes), Is.TypeOf<Commitlesung.CommitsUngueltig>());
        Assert.That(Lies(viele), Is.TypeOf<Commitlesung.ZuViele>());
        Assert.That(Lies(leere), Is.TypeOf<Commitlesung.ZuViele>());
    }
}
