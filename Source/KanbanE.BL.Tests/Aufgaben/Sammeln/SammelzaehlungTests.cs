using System.Text;
using KanbanE.BL.Aufgaben.Sammeln;

namespace KanbanE.BL.Tests.Aufgaben.Sammeln;

// B1471 (Angriffsmatrix I0036 D1–D5, M1): gezählt wird dasselbe, was später gelesen wird, vor jedem JsonDocument.
[TestFixture]
public sealed class SammelzaehlungTests
{
    [TestCase(0, "Leer")]
    [TestCase(1, "Gezaehlt")]
    [TestCase(4999, "Gezaehlt")]
    [TestCase(5000, "Gezaehlt")]
    [TestCase(5001, "ZuViele")]
    [TestCase(100_000, "ZuViele")]
    public void D1_Wenn_n_Eintraege_kommen_dann_gilt_die_Grenze_5000_genau(int anzahl, string erwartet)
    {
        var koerper = "{\"aenderungen\":[" + string.Join(',', Enumerable.Repeat("{}", anzahl)) + "]}";

        var ergebnis = Sammelzaehlung.Zaehle(Encoding.UTF8.GetBytes(koerper), "aenderungen");

        Assert.That(ergebnis.GetType().Name, Is.EqualTo(erwartet));
        if (ergebnis is Sammelzaehlergebnis.Gezaehlt gezaehlt)
        {
            Assert.That(gezaehlt.Anzahl, Is.EqualTo(anzahl));
        }
    }

    [TestCase("""{"aenderungen":[{"titel":"a]b"},{"titel":"],["},{"titel":"},{"}]}""", 3)]
    [TestCase("""{"aenderungen":[{"titel":"\"]"},{"titel":"\\"}]}""", 2)]
    [TestCase("""{"aenderungen":[{"labels":[["x","y"],["z"]]},{"a":{"b":[1,2,3]}}]}""", 2)]
    [TestCase("""{"aenderungen":[1,2,3,[4,5],"six",null,true]}""", 7)]
    [TestCase("""{"x":{"aenderungen":[1,2,3]},"aenderungen":[1]}""", 1)]
    [TestCase("""{"x":"aenderungen","aenderungen":[1,2]}""", 2)]
    [TestCase("{\n  \"aenderungen\" : [ { } ,\n { } ]\n}", 2)]
    public void D4_Wenn_Zeichen_der_Gliederung_in_Texten_oder_Verschachtelung_stehen_dann_zaehlt_nur_Tiefe_eins(string koerper, int anzahl)
    {
        var ergebnis = Sammelzaehlung.Zaehle(Encoding.UTF8.GetBytes(koerper), "aenderungen");

        Assert.That(ergebnis, Is.EqualTo(new Sammelzaehlergebnis.Gezaehlt(anzahl)));
    }

    [TestCase("""{"aenderungen":[{}],"aenderungen":[{},{}]}""")]
    [TestCase("""{"aenderungen":{}}""")]
    [TestCase("""{"aenderungen":null}""")]
    [TestCase("""{"aenderungen":"[]"}""")]
    [TestCase("""{}""")]
    [TestCase("""[]""")]
    [TestCase("""null""")]
    [TestCase("""{"aenderungen":[{}]""")]
    [TestCase("""{"aenderungen":[{}]}x""")]
    [TestCase("""{"aenderungen":[{}],}""")]
    [TestCase("""{"aenderungen":[{},]}""")]
    [TestCase("""{"aenderungen":[{}] /* c */}""")]
    [TestCase("")]
    public void D3_D2_Wenn_die_Wurzel_das_Feld_nicht_genau_einmal_als_Array_traegt_oder_die_Syntax_bricht_dann_ungueltig(string koerper)
    {
        var ergebnis = Sammelzaehlung.Zaehle(Encoding.UTF8.GetBytes(koerper), "aenderungen");

        Assert.That(ergebnis, Is.TypeOf<Sammelzaehlergebnis.Ungueltig>());
    }

    [Test]
    public void D3_Wenn_zwei_Felder_mit_verschiedener_Schreibweise_vorkommen_dann_zaehlt_nur_das_genaue_Feld()
    {
        var ergebnis = Sammelzaehlung.Zaehle(Encoding.UTF8.GetBytes("""{"aenderungen":[{}],"Aenderungen":[{},{}]}"""), "aenderungen");

        Assert.That(ergebnis, Is.EqualTo(new Sammelzaehlergebnis.Gezaehlt(1)), "die Zählung zählt nur das Feld; das spätere Lesen verwirft das unbekannte zweite Feld");
    }

    [Test]
    public void D5_Wenn_die_Tiefe_die_Grenze_ueberschreitet_dann_ungueltig_statt_Absturz()
    {
        var tief = "{\"aenderungen\":[" + new string('[', 100) + new string(']', 100) + "]}";

        var ergebnis = Sammelzaehlung.Zaehle(Encoding.UTF8.GetBytes(tief), "aenderungen");

        Assert.That(ergebnis, Is.TypeOf<Sammelzaehlergebnis.Ungueltig>());
    }

    [Test]
    public void D1_Wenn_5000_grosse_Eintraege_kommen_dann_baut_die_Zaehlung_kein_Dokument_und_haelt_den_Speicher_flach()
    {
        var eintrag = "{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"titel\":\"" + new string('x', 1000) + "\"}";
        var koerper = Encoding.UTF8.GetBytes("{\"aenderungen\":[" + string.Join(',', Enumerable.Repeat(eintrag, 5000)) + "]}");
        Sammelzaehlung.Zaehle(koerper, "aenderungen");

        var vor = GC.GetAllocatedBytesForCurrentThread();
        var ergebnis = Sammelzaehlung.Zaehle(koerper, "aenderungen");
        var belegt = GC.GetAllocatedBytesForCurrentThread() - vor;

        Assert.That(ergebnis, Is.EqualTo(new Sammelzaehlergebnis.Gezaehlt(5000)));
        Assert.That(belegt, Is.LessThanOrEqualTo(64 * 1024), $"Allokationsbudget der Zählung über {koerper.Length} Byte Körper");
    }
}
