using System.Text;
using KanbanE.BL.Aufgaben.Sammeln;

namespace KanbanE.BL.Tests.Aufgaben.Sammeln;

// B1480 (Angriffsmatrix I0036 D4, M1): jede Zeichenfolge, die eine naive Zählung täuscht, an jeder Grenze der Zahl — die Zählung sagt dasselbe wie das Lesen.
[TestFixture]
public sealed class SammelzaehlungRasterTests
{
    // Zeichenfolgen als Inhalt eines JSON-Textes (schon maskiert), die Komma, Klammern, Anführungszeichen und Maskierungen in Werten tragen.
    private static readonly string[] Zeichenfolgen =
    [
        "a,b", "{", "}", "[", "]", "},{", "],[", "\\\"", "\\\\", "\\\\\\\"", "\\u005d", "\\u007d", "\\u002c", "\\u0022", "{\\\"aufgabe\\\":\\\"x\\\"}", "[{},{},{}]",
        "\\\"aenderungen\\\":[", "äöü", "😀", ",,,,", "]]]]]]", "}}}}}}"
    ];

    public static IEnumerable<TestCaseData> Raster()
    {
        foreach (var zeichenfolge in Zeichenfolgen)
        {
            foreach (var anzahl in new[] { 1, 2, 5000, 5001 })
            {
                yield return new TestCaseData(zeichenfolge, anzahl).SetName($"D4_Wenn_{anzahl}_Eintraege_die_Zeichenfolge_{Beschreibung(zeichenfolge)}_tragen_dann_zaehlt_nur_Tiefe_eins");
            }
        }
    }

    [TestCaseSource(nameof(Raster))]
    public void D4_Wenn_Eintraege_Gliederungszeichen_in_Werten_tragen_dann_zaehlt_nur_Tiefe_eins(string zeichenfolge, int anzahl)
    {
        var eintraege = Enumerable.Range(0, anzahl).Select(_ => $"{{\"titel\":\"{zeichenfolge}\",\"labels\":[\"{zeichenfolge}\"]}}");
        var koerper = Encoding.UTF8.GetBytes("{\"aenderungen\":[" + string.Join(',', eintraege) + "]}");

        var ergebnis = Sammelzaehlung.Zaehle(koerper, "aenderungen");

        var erwartet = anzahl > 5000 ? (Sammelzaehlergebnis)new Sammelzaehlergebnis.ZuViele() : new Sammelzaehlergebnis.Gezaehlt(anzahl);
        Assert.That(ergebnis, Is.EqualTo(erwartet));
    }

    [Test]
    public void D4_Wenn_das_Feld_am_Ende_des_Koerpers_steht_oder_der_Koerper_dort_bricht_dann_gilt_dieselbe_Grenze()
    {
        foreach (var anzahl in new[] { 5000, 5001 })
        {
            var eintraege = string.Join(',', Enumerable.Repeat("{\"titel\":\"x\"}", anzahl));
            var amEnde = Sammelzaehlung.Zaehle(Encoding.UTF8.GetBytes($"{{\"x\":1,\"aenderungen\":[{eintraege}]}}"), "aenderungen");
            var abgebrochen = Sammelzaehlung.Zaehle(Encoding.UTF8.GetBytes($"{{\"aenderungen\":[{eintraege}"), "aenderungen");

            Assert.That(amEnde, Is.EqualTo(anzahl > 5000 ? new Sammelzaehlergebnis.ZuViele() : new Sammelzaehlergebnis.Gezaehlt(anzahl)));
            Assert.That(abgebrochen, Is.TypeOf<Sammelzaehlergebnis.Ungueltig>().Or.TypeOf<Sammelzaehlergebnis.ZuViele>(), "ein gebrochener Körper ist nie gezählt");
        }
    }

    private static string Beschreibung(string zeichenfolge) =>
        string.Concat(zeichenfolge.Select(zeichen => char.IsLetterOrDigit(zeichen) ? zeichen.ToString() : $"_{(int)zeichen:x}")).Replace("__", "_");
}
