using System.Text;
using System.Text.RegularExpressions;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;

namespace KanbanE.BL.Tests.Aufgaben.Aufgabenherkunft;

// B0534 (R00047 K2, Angriffsmatrix I0108 P8, E1, E3, E4, E5): dieselben Tabellen prüft das Browser-Modul aufgabe-herkunft.js.
[TestFixture]
public sealed class AufgabenherkunftspruefungTests
{
    // Unicode White_Space (PropList.txt) und die Formatzeichen der Angriffsmatrix E3, unabhängig von der Laufzeit aufgeschrieben.
    private static readonly int[] Leerraum =
    [
        0x0009, 0x000A, 0x000B, 0x000C, 0x000D, 0x0020, 0x0085, 0x00A0, 0x1680, 0x2000, 0x2001, 0x2002, 0x2003, 0x2004, 0x2005,
        0x2006, 0x2007, 0x2008, 0x2009, 0x200A, 0x2028, 0x2029, 0x202F, 0x205F, 0x3000
    ];

    private static readonly (int Von, int Bis)[] Format =
    [
        (0x00AD, 0x00AD), (0x061C, 0x061C), (0x200B, 0x200F), (0x202A, 0x202E), (0x2060, 0x2064), (0x2066, 0x2069), (0xFEFF, 0xFEFF),
        (0xFFF9, 0xFFFB), (0xE0001, 0xE0001), (0xE0020, 0xE007F)
    ];

    [TestCase("kd:I0007", "kd", "I0007")]
    [TestCase("kd:R00014", "kd", "R00014")]
    [TestCase("kd:3f2a9c1", "kd", "3f2a9c1")]
    [TestCase("kd:a:b", "kd", "a:b")]
    [TestCase("kd:a/b", "kd", "a/b")]
    [TestCase("kd:50%", "kd", "50%")]
    [TestCase("kd:i0007", "kd", "i0007")]
    [TestCase("kd:%41", "kd", "%41")]
    [TestCase("abcdefgh:x", "abcdefgh", "x")]
    [TestCase("kd:a+b", "kd", "a+b")]
    [TestCase("kd:￾", "kd", "￾")]
    public void Wenn_das_Element_Kuerzel_und_Verweis_hat_dann_trennt_die_Regel_am_ersten_Doppelpunkt(string element, string kuerzel, string verweis)
    {
        var angabe = Aufgabenherkunftspruefung.Pruefe(element);

        Assert.That(angabe, Is.EqualTo(new Aufgabenherkunftsangabe(kuerzel, verweis)));
    }

    [TestCase("a")]
    [TestCase("😀")]
    [TestCase("é")]
    public void Wenn_der_Verweis_100_Codepunkte_hat_dann_gilt_er_und_mit_101_nicht(string baustein)
    {
        var hundert = Verweis(baustein, 100);
        var hunderteins = Verweis(baustein, 101);

        Assert.That(Aufgabenherkunftspruefung.Pruefe("kd:" + hundert)?.Verweis, Is.EqualTo(hundert));
        Assert.That(Aufgabenherkunftspruefung.Pruefe("kd:" + hunderteins), Is.Null);
    }

    [TestCase("I0007")]
    [TestCase(":I0007")]
    [TestCase("kd:")]
    [TestCase("")]
    [TestCase(":")]
    [TestCase("KD:I0007")]
    [TestCase("Kd:I0007")]
    [TestCase("k d:I0007")]
    [TestCase("kd :I0007")]
    [TestCase("kd‌:I0007")]
    [TestCase("ｋｄ:I0007")]
    [TestCase("kd٣:I0007")]
    [TestCase("kd\0:I0007")]
    [TestCase("abcdefghi:I0007")]
    [TestCase("K:x")]
    [TestCase("ı:x")]
    [TestCase("kd:I 0007")]
    [TestCase("kd:I0007 ")]
    [TestCase(" kd:I0007")]
    public void Wenn_Kuerzel_oder_Verweis_die_Form_verletzen_dann_ist_das_Element_ungueltig(string element)
    {
        Assert.That(Aufgabenherkunftspruefung.Pruefe(element), Is.Null);
    }

    [Test]
    public void Wenn_der_Verweis_Leerraum_ein_Steuer_oder_Formatzeichen_enthaelt_dann_ist_er_an_jeder_Stelle_ungueltig()
    {
        var zeichen = Leerraum.Concat(Steuerzeichen()).Concat(Format.SelectMany(bereich => Enumerable.Range(bereich.Von, bereich.Bis - bereich.Von + 1)));
        var angenommen = new List<string>();

        foreach (var codepunkt in zeichen)
        {
            var text = char.ConvertFromUtf32(codepunkt);
            foreach (var verweis in new[] { text + "I0007", "I0" + text + "007", "I0007" + text })
            {
                if (Aufgabenherkunftspruefung.Pruefe("kd:" + verweis) is not null)
                {
                    angenommen.Add($"U+{codepunkt:X4}");
                }
            }
        }

        Assert.That(angenommen, Is.Empty);
        Assert.That(Aufgabenherkunftspruefung.Pruefe("kd:I0007"), Is.Not.Null, "Positivkontrolle");
    }

    // Einzelne Ersatzzeichen überleben weder Attribut noch Testnamen, deshalb maskiert und im Test gebaut.
    [TestCase("hohes allein", "\\ud83d")]
    [TestCase("tiefes allein", "a\\ude00")]
    [TestCase("vertauschtes Paar", "\\ude00\\ud83d")]
    public void Wenn_der_Verweis_ein_unpaariges_Ersatzzeichen_enthaelt_dann_ist_er_ungueltig(string variante, string maskiert)
    {
        var verweis = Regex.Unescape(maskiert);

        Assert.That(Aufgabenherkunftspruefung.Pruefe("kd:" + verweis), Is.Null, variante);
    }

    [TestCase("I0007", 5)]
    [TestCase("😀😀", 2)]
    [TestCase("é", 2)]
    public void Wenn_ein_Verweis_gezaehlt_wird_dann_in_Codepunkten(string verweis, int laenge)
    {
        Assert.That(Aufgabenherkunftspruefung.Laenge(verweis), Is.EqualTo(laenge));
    }

    private static IEnumerable<int> Steuerzeichen() => Enumerable.Range(0x00, 0x20).Concat(Enumerable.Range(0x7F, 0x21));

    private static string Verweis(string baustein, int codepunkte)
    {
        var text = new StringBuilder();
        var gezaehlt = 0;
        while (gezaehlt < codepunkte)
        {
            text.Append(baustein);
            gezaehlt += baustein.EnumerateRunes().Count();
        }

        var ueberzaehlig = gezaehlt - codepunkte;
        text.Length -= ueberzaehlig;
        return text.ToString();
    }
}
