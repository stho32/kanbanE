using System.Globalization;
using System.Text.Json;
using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Tests.Aufgaben.Kommentare;

// B1226 (R00120; ADR-0080 Festlegung 3; Angriffsmatrix I0241 B2, C1–C6): der Körper des Kommentarwegs ohne Datenbank und ohne Uhr.
// Reihenfolge der Form (Entscheidung E1): erst die Feldmenge (anfrage.ungueltig), dann zeitpunkt, dann text.
[TestFixture]
public sealed class KommentarkoerperleserTests
{
    private const string Zeitpunkt = "2026-03-01T09:00:00+01:00";
    private static readonly DateTimeOffset ZeitpunktUtc = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private static Kommentarkoerper Lies(string json)
    {
        using var dokument = JsonDocument.Parse(json);
        return Kommentarkoerperleser.Lies(dokument.RootElement);
    }

    [Test]
    public void Wenn_text_und_zeitpunkt_kommen_dann_liest_er_den_Text_und_den_Wunsch_als_UTC()
    {
        var gelesen = Lies($$"""{"text":"a","zeitpunkt":"{{Zeitpunkt}}"}""");

        Assert.That(gelesen, Is.EqualTo(new Kommentarkoerper("a", new Nachtragswunsch(ZeitpunktUtc), null)));
        Assert.That(gelesen.Wunsch!.Zeitpunkt.Offset, Is.EqualTo(TimeSpan.Zero));
    }

    [TestCase("""{"text":"a"}""")]
    [TestCase("""{"text":"a","zeitpunkt":null}""")]
    public void Wenn_zeitpunkt_fehlt_oder_null_ist_dann_gibt_es_keinen_Wunsch(string json)
    {
        Assert.That(Lies(json), Is.EqualTo(new Kommentarkoerper("a", null, null)));
    }

    [TestCase("""{}""", "")]
    [TestCase("""{"text":null}""", "")]
    [TestCase("""{"zeitpunkt":null}""", "")]
    public void Wenn_der_Text_fehlt_oder_null_ist_dann_ist_er_leer_und_die_Textregel_urteilt(string json, string text)
    {
        Assert.That(Lies(json).Text, Is.EqualTo(text));
        Assert.That(Lies(json).Grund, Is.Null);
    }

    [TestCase("""{"text":5}""")]
    [TestCase("""{"text":true}""")]
    [TestCase("""{"text":[]}""")]
    [TestCase("""{"text":{}}""")]
    public void Wenn_der_Text_kein_String_ist_dann_kommentar_ungueltig(string json)
    {
        Assert.That(Lies(json), Is.EqualTo(new Kommentarkoerper(null, null, "kommentar.ungueltig")));
    }

    // Die Formtabelle ist die von Anlegen und Bewegen (Nachtragswunsch.Lies); hier nur Stichproben, damit eine Kopie im Leser auffällt.
    [TestCase("\"2026-03-01T09:00:00\"")]
    [TestCase("\"2026-03-01\"")]
    [TestCase("\" 2026-03-01T08:00:00Z\"")]
    [TestCase("\"2026-03-01t08:00:00Z\"")]
    [TestCase("\"2026-03-01T08:00:00z\"")]
    [TestCase("\"2026-03-01 08:00:00Z\"")]
    [TestCase("\"2026-03-01T08:00:00.12345678Z\"")]
    [TestCase("\"2026-03-01T08:59:60Z\"")]
    [TestCase("5")]
    [TestCase("true")]
    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("\"\"")]
    public void C1_Wenn_der_Wert_von_zeitpunkt_keine_feste_Form_hat_dann_zeitpunkt_ungueltig(string wert)
    {
        Assert.That(Lies($$"""{"text":"a","zeitpunkt":{{wert}}}"""), Is.EqualTo(new Kommentarkoerper(null, null, Nachtragscodes.Ungueltig)));
    }

    [TestCase("""{"text":"a","zeitpunkt":"2026-03-01T08:00:00Z","zeitpunkt":null}""")]
    [TestCase("""{"text":"a","zeitpunkt":null,"zeitpunkt":"2026-03-01T08:00:00Z"}""")]
    [TestCase("""{"text":"a","zeitpunkt":"2026-03-01T08:00:00Z","zeitpunkt":"2026-03-02T08:00:00Z"}""")]
    [TestCase("""{"text":"a","zeitpunkt":"2026-03-01T08:00:00Z","zeitpunkt":"2026-03-01T08:00:00Z"}""")]
    public void C2_Wenn_zeitpunkt_doppelt_vorkommt_dann_zeitpunkt_ungueltig_und_nie_der_letzte_gewinnt(string json)
    {
        Assert.That(Lies(json), Is.EqualTo(new Kommentarkoerper(null, null, Nachtragscodes.Ungueltig)));
    }

    [TestCase("Zeitpunkt", "\"2026-03-01T08:00:00Z\"")]
    [TestCase("ZEITPUNKT", "null")]
    [TestCase("zeitPunkt", "\"2026-03-01T08:00:00Z\"")]
    [TestCase("zeitPunkt", "null")]
    public void C4_Wenn_der_Name_von_zeitpunkt_anders_geschrieben_ist_dann_zeitpunkt_ungueltig_und_nicht_Fremdfeld(string name, string wert)
    {
        Assert.That(Lies($$"""{"text":"a","{{name}}":{{wert}}}"""), Is.EqualTo(new Kommentarkoerper(null, null, Nachtragscodes.Ungueltig)));
    }

    [Test]
    public void C4_Die_Schreibweisen_sind_unter_tr_TR_dieselben()
    {
        var vorher = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.That(Lies("""{"text":"a","ZEITPUNKT":null}""").Grund, Is.EqualTo(Nachtragscodes.Ungueltig));
            Assert.That(Lies("""{"text":"a","zeitpunkt":"2026-03-01T08:00:00Z"}""").Wunsch, Is.Not.Null);
            Assert.That(Lies("""{"TEXT":"a"}""").Grund, Is.EqualTo("anfrage.ungueltig"));
        }
        finally
        {
            CultureInfo.CurrentCulture = vorher;
        }
    }

    [TestCase("""{"Text":"a"}""")]
    [TestCase("""{"TEXT":"a"}""")]
    [TestCase("""{"text ":"a"}""")]
    [TestCase("""{"text":"a","text":"b"}""")]
    [TestCase("""{"text":"a","text":"b","zeitpunkt":"2026-03-01T08:00:00Z"}""")]
    public void C3_Wenn_der_Textname_anders_geschrieben_ist_oder_doppelt_kommt_dann_anfrage_ungueltig(string json)
    {
        Assert.That(Lies(json), Is.EqualTo(new Kommentarkoerper(null, null, "anfrage.ungueltig")));
    }

    [Test]
    public void C5_Wenn_der_Name_von_zeitpunkt_einen_Escape_traegt_dann_ist_er_zeitpunkt()
    {
        var gelesen = Lies("""{"text":"a","zeitpunkt":"2026-03-01T08:00:00Z"}""");

        Assert.That(gelesen.Wunsch, Is.EqualTo(new Nachtragswunsch(ZeitpunktUtc)));
    }

    private static readonly string[] Fremdfelder =
    [
        "geschriebenAm", "GeschriebenAm", "nachgetragen", "person", "personId", "benutzer", "benutzerId", "kuerzel", "id", "aufgabe", "aufgabeId",
        "nr", "version", "angelegtAm"
    ];

    [Test]
    public void C6_Wenn_ein_Fremdfeld_kommt_dann_anfrage_ungueltig_auch_neben_gueltigem_zeitpunkt()
    {
        foreach (var feld in Fremdfelder)
        {
            foreach (var wert in new[] { "1", "true", "false", "0", "\"x\"", "null" })
            {
                Assert.That(Lies($$"""{"text":"a","{{feld}}":{{wert}}}""").Grund, Is.EqualTo("anfrage.ungueltig"), feld);
                Assert.That(Lies($$"""{"text":"a","zeitpunkt":"{{Zeitpunkt}}","{{feld}}":{{wert}}}""").Grund, Is.EqualTo("anfrage.ungueltig"), feld);
            }
        }
    }

    [Test]
    public void B2_Wenn_mehrere_Formfehler_kommen_dann_gewinnt_die_Reihenfolge_Feldmenge_zeitpunkt_text()
    {
        Assert.That(Lies("""{"text":"a","zeitpunkt":"x","geschriebenAm":"2026-03-01T08:00:00Z"}""").Grund, Is.EqualTo("anfrage.ungueltig"));
        Assert.That(Lies("""{"text":5,"zeitpunkt":"x"}""").Grund, Is.EqualTo(Nachtragscodes.Ungueltig));
        Assert.That(Lies("""{"text":5,"geschriebenAm":1}""").Grund, Is.EqualTo("anfrage.ungueltig"));
        Assert.That(Lies("""{"text":"","zeitpunkt":"2026-03-01T09:00:00"}""").Grund, Is.EqualTo(Nachtragscodes.Ungueltig));
    }
}
