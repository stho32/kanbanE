using System.Text.Json;
using KanbanE.BL.Boards.Fever;

namespace KanbanE.BL.Tests.Boards.Fever;

// B1334 (R00131, Angriffsmatrix I0081 B5, D1–D4, D7–D10): die Wertregeln je Feld — kleinster und größter zulässiger Wert, je einer außerhalb, nur die Schreibweise ganzer Zahlen,
// nur die genauen Wörter der Auflösung, ein strenger Kalendertag. Die Listen und Grenzen stehen je einmal (Feverperzentil, Feverwochentage, Feveraufloesung, Fevertermin).
[TestFixture]
public sealed class FeverwertregelnTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    [TestCase("1", 1)]
    [TestCase("14", 14)]
    [TestCase("3650", 3650)]
    public void Wenn_der_Puffer_eine_ganze_Zahl_von_1_bis_3650_ist_dann_gilt_er(string wert, int erwartet)
    {
        Assert.That(Feverpuffer.Pruefe(Json(wert)), Is.EqualTo(erwartet));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("-0")]
    [TestCase("3651")]
    [TestCase("2147483647")]
    [TestCase("2147483648")]
    [TestCase("99999999999999999999")]
    [TestCase("1.0")]
    [TestCase("1.5")]
    [TestCase("1e1")]
    [TestCase("1E+1")]
    [TestCase("14.0")]
    [TestCase("\"14\"")]
    [TestCase("true")]
    [TestCase("[14]")]
    [TestCase("{\"a\":1}")]
    [TestCase("\"\"")]
    public void Wenn_der_Puffer_keine_ganze_Zahl_in_der_Spanne_ist_dann_gilt_er_nicht(string wert)
    {
        Assert.That(Feverpuffer.Pruefe(Json(wert)), Is.Null);
    }

    [TestCase("50")]
    [TestCase("70")]
    [TestCase("85")]
    [TestCase("95")]
    public void Wenn_das_Perzentil_50_70_85_oder_95_ist_dann_gilt_es(string wert)
    {
        Assert.That(Feverperzentil.Pruefe(Json(wert)), Is.EqualTo(int.Parse(wert)));
    }

    [TestCase("0")]
    [TestCase("49")]
    [TestCase("51")]
    [TestCase("90")]
    [TestCase("96")]
    [TestCase("100")]
    [TestCase("95.0")]
    [TestCase("9.5e1")]
    [TestCase("\"95\"")]
    [TestCase("[95]")]
    [TestCase("true")]
    public void Wenn_das_Perzentil_nicht_in_der_Liste_steht_oder_anders_geschrieben_ist_dann_gilt_es_nicht(string wert)
    {
        Assert.That(Feverperzentil.Pruefe(Json(wert)), Is.Null);
    }

    [TestCase("5")]
    [TestCase("7")]
    public void Wenn_die_Woche_5_oder_7_ist_dann_gilt_sie(string wert)
    {
        Assert.That(Feverwochentage.Pruefe(Json(wert)), Is.EqualTo(int.Parse(wert)));
    }

    [TestCase("0")]
    [TestCase("1")]
    [TestCase("4")]
    [TestCase("6")]
    [TestCase("8")]
    [TestCase("5.0")]
    [TestCase("\"5\"")]
    [TestCase("\"7\"")]
    [TestCase("true")]
    public void Wenn_die_Woche_weder_5_noch_7_ist_dann_gilt_sie_nicht(string wert)
    {
        Assert.That(Feverwochentage.Pruefe(Json(wert)), Is.Null);
    }

    [TestCase("""{"von":0,"bis":1000}""", 0, 1000)]
    [TestCase("""{"von":1000,"bis":0}""", 1000, 0)]
    [TestCase("""{"bis":70,"von":10}""", 10, 70)]
    public void Wenn_die_Zone_zwei_ganze_Grenzen_von_0_bis_1000_hat_dann_gilt_sie_ohne_Ordnung_innerhalb_der_Zone(string wert, int von, int bis)
    {
        Assert.That(Feverzone.Pruefe(Json(wert)), Is.EqualTo(new Feverzone(von, bis)));
    }

    [TestCase("""{"von":-1,"bis":70}""")]
    [TestCase("""{"von":10,"bis":1001}""")]
    [TestCase("""{"von":2.5,"bis":70}""")]
    [TestCase("""{"von":1e2,"bis":70}""")]
    [TestCase("""{"von":"10","bis":70}""")]
    [TestCase("""{"von":10}""")]
    [TestCase("""{"bis":70}""")]
    [TestCase("""{"von":null,"bis":null}""")]
    [TestCase("""{"von":10,"bis":70,"x":1}""")]
    [TestCase("""{}""")]
    [TestCase("""[10,70]""")]
    [TestCase("""10""")]
    [TestCase("""true""")]
    public void Wenn_die_Zone_keine_vollstaendige_Zone_aus_zwei_ganzen_Grenzen_ist_dann_gilt_sie_nicht(string wert)
    {
        Assert.That(Feverzone.Pruefe(Json(wert)), Is.Null);
    }

    [TestCase("\"tag\"", 1)]
    [TestCase("\"woche\"", 7)]
    [TestCase("\"monat\"", 30)]
    public void Wenn_die_Aufloesung_ein_genaues_Wort_ist_dann_sind_es_1_7_oder_30_Tage(string wert, int tage)
    {
        Assert.That(Feveraufloesung.Pruefe(Json(wert)), Is.EqualTo(tage));
        Assert.That(Feveraufloesung.Wort(tage), Is.EqualTo(JsonSerializer.Deserialize<string>(wert)));
    }

    [TestCase("\"Tag\"")]
    [TestCase("\"TAG\"")]
    [TestCase("\" tag\"")]
    [TestCase("\"tag \"")]
    [TestCase("\"tag\\n\"")]
    [TestCase("\"tag\\u0000\"")]
    [TestCase("\"tage\"")]
    [TestCase("\"week\"")]
    [TestCase("\"İ\"")]
    [TestCase("\"\"")]
    [TestCase("\"null\"")]
    [TestCase("1")]
    [TestCase("7")]
    [TestCase("30")]
    [TestCase("true")]
    public void Wenn_die_Aufloesung_kein_genaues_Wort_ist_dann_gilt_sie_nicht(string wert)
    {
        Assert.That(Feveraufloesung.Pruefe(Json(wert)), Is.Null);
    }

    [TestCase("\"2000-01-01\"", 2000, 1, 1)]
    [TestCase("\"2100-12-31\"", 2100, 12, 31)]
    [TestCase("\"2028-02-29\"", 2028, 2, 29)]
    [TestCase("\"2026-12-31\"", 2026, 12, 31)]
    public void Wenn_der_Zieltermin_ein_strenger_Kalendertag_von_2000_bis_2100_ist_dann_gilt_er_ohne_Zeitzone(string wert, int jahr, int monat, int tag)
    {
        Assert.That(Fevertermin.Pruefe(Json(wert)), Is.EqualTo(new DateOnly(jahr, monat, tag)));
    }

    [TestCase("\"1999-12-31\"")]
    [TestCase("\"2101-01-01\"")]
    [TestCase("\"0001-01-01\"")]
    [TestCase("\"9999-12-31\"")]
    [TestCase("\"2026-02-30\"")]
    [TestCase("\"2027-02-29\"")]
    [TestCase("\"2026-13-01\"")]
    [TestCase("\"2026-00-10\"")]
    [TestCase("\"2026-11-00\"")]
    [TestCase("\"2026-12-31T10:00\"")]
    [TestCase("\"2026-12-31 \"")]
    [TestCase("\" 2026-12-31\"")]
    [TestCase("\"31.12.2026\"")]
    [TestCase("\"2026-1-1\"")]
    [TestCase("\"+2026-12-31\"")]
    [TestCase("\"20261231\"")]
    [TestCase("\"２０２６-１２-３１\"")]
    [TestCase("\"٢٠٢٦-١٢-٣١\"")]
    [TestCase("\"2026\\u201112-31\"")]
    [TestCase("\"2026-12-31\\u200b\"")]
    [TestCase("\"2026-12-31\\u0000\"")]
    [TestCase("\"\"")]
    [TestCase("\" \"")]
    [TestCase("\"null\"")]
    [TestCase("20261231")]
    [TestCase("[\"2026-12-31\"]")]
    [TestCase("{\"a\":1}")]
    [TestCase("true")]
    [TestCase("1.5")]
    public void Wenn_der_Zieltermin_kein_strenger_Kalendertag_in_der_Spanne_ist_dann_gilt_er_nicht(string wert)
    {
        Assert.That(Fevertermin.Pruefe(Json(wert)), Is.Null);
    }

    [Test]
    public void Wenn_die_Vorgaben_gelesen_werden_dann_sind_es_die_Werte_wie_in_kanbanD()
    {
        Assert.That((Feverstandard.Perzentil, Feverstandard.Wochentage, Feverstandard.Gelb, Feverstandard.Rot, Feverstandard.AufloesungInTagen),
            Is.EqualTo((95, 5, new Feverzone(10, 70), new Feverzone(30, 100), 1)));
        Assert.That(Feverperzentil.Erlaubt, Does.Contain(Feverstandard.Perzentil));
        Assert.That(Feverwochentage.Erlaubt, Does.Contain(Feverstandard.Wochentage));
        Assert.That(Feveraufloesung.Erlaubt.Select(eintrag => eintrag.Tage), Does.Contain(Feverstandard.AufloesungInTagen));
    }
}
