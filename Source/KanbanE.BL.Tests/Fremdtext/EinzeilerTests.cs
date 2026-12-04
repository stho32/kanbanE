using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Tests.Fremdtext;

// R00061, B0689: eine Zeichenregel für jeden einzeiligen Fremdtext (ADR-0052 Teil 2).
[TestFixture]
public sealed class EinzeilerTests
{
    [TestCase("Alpha\u200B", "Nullbreite Leerstelle")]
    [TestCase("\u202Eabc", "Rechts-nach-links-Überschreibung")]
    [TestCase("Al\u2028pha", "Zeilentrenner")]
    [TestCase("Al\u2029pha", "Absatztrenner")]
    [TestCase("Al\u0007pha", "Glocke")]
    [TestCase("Al\u0085pha", "Nächste Zeile")]
    [TestCase("Alpha\t", "Tabulator am Rand")]
    [TestCase("\nAlpha", "Zeilenumbruch am Rand")]
    [TestCase("Login\u200Ereparieren", "LRM")]
    [TestCase("Login\u200Freparieren", "RLM")]
    [TestCase("\u061C", "ALM allein")]
    [TestCase("a\u061Cb", "ALM")]
    [TestCase("\uFEFFx", "Byte-Order-Mark")]
    [TestCase("\u00ADx", "weicher Trennstrich")]
    [TestCase("x\U000E0001", "Tag-Sprachkennung")]
    [TestCase("x\U000E0067", "Tag-Buchstabe")]
    [TestCase("a\u2066b\u2069", "Isolate")]
    [TestCase("a\u2060b", "Wortverbinder")]
    [TestCase("a\uFFF9b", "Anmerkungsanker")]
    [TestCase("\u200DAlpha", "ZWJ am Anfang")]
    [TestCase("Alpha\u200D", "ZWJ am Ende")]
    [TestCase("Al\u200D\u200Dpha", "ZWJ doppelt")]
    [TestCase("Al\u200C\u200Dpha", "ZWNJ und ZWJ nebeneinander")]
    [TestCase("Al \u200Dpha", "ZWJ neben Leerzeichen")]
    [TestCase("Al\u200D pha", "ZWJ vor Leerzeichen")]
    [TestCase("Al\u200D\u200Bpha", "ZWJ neben verbotenem Zeichen")]
    [TestCase("  \u200D  ", "ZWJ allein zwischen Leerzeichen")]
    [TestCase("", "leer")]
    [TestCase("   ", "nur Leerzeichen")]
    [TestCase("\u034F", "nur Kombinationszeichen")]
    public void Wenn_der_Text_ein_verbotenes_Zeichen_traegt_oder_nichts_Sichtbares_hat_dann_ist_er_ungueltig(string roh, string fall)
    {
        var text = Einzeiler.Pruefe(roh);

        Assert.That(text, Is.Null, fall);
    }

    // Attributwerte tragen kein einzelnes Surrogat (die Metadaten ersetzen es durch U+FFFD), daher hier zusammengesetzt.
    [Test]
    public void Wenn_der_Text_ein_Surrogat_ohne_Partner_traegt_dann_ist_er_ungueltig_und_die_Pruefung_wirft_nicht()
    {
        string[] kaputt = ["a" + (char)0xD800, (char)0xDC00 + "a", string.Concat((char)0xDE00, (char)0xD83D), "Al" + (char)0xD83D + "pha"];

        var urteile = kaputt.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(urteile, Is.All.Null);
    }

    [Test]
    public void Wenn_der_Text_fehlt_dann_ist_er_ungueltig()
    {
        Assert.That(Einzeiler.Pruefe(null), Is.Null);
    }

    [TestCase("Alpha", "Alpha")]
    [TestCase("\U0001F468\u200D\U0001F469", "\U0001F468\u200D\U0001F469")]
    [TestCase("\u2764\uFE0F\u200D\U0001F525", "\u2764\uFE0F\u200D\U0001F525")]
    [TestCase("\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645")]
    [TestCase("Al\u200Dpha", "Al\u200Dpha")]
    [TestCase("  Rene\u0301  ", "Ren\u00E9")]
    [TestCase("\u00A0Alpha\u3000", "Alpha")]
    [TestCase("\u115FNord", "Nord")]
    [TestCase("Sued\u1160", "Sued")]
    [TestCase(" \u3164 West \u2800 ", "West")]
    [TestCase("\uFFA0Ost\uFFA0", "Ost")]
    [TestCase("\u2800 \U0001F600 \u2800", "\U0001F600")]
    [TestCase("\u1100\u1160\u1102", "\u1100\u1160\u1102")]
    [TestCase("\u2801\u2800\u2803", "\u2801\u2800\u2803")]
    [TestCase("\u1100\u1161", "\uAC00")]
    [TestCase("\u1820\u180B", "\u1820\u180B")]
    [TestCase("\u2764\uFE0F", "\u2764\uFE0F")]
    [TestCase("\u79B0\U000E0100", "\u79B0\U000E0100")]
    [TestCase("a\uFFFF", "a\uFFFF")]
    [TestCase("a\uFDD0", "a\uFDD0")]
    [TestCase("a\U0010FFFF", "a\U0010FFFF")]
    [TestCase("a\uE000", "a\uE000")]
    [TestCase("e\u0301\u0308", "\u00E9\u0308")]
    [TestCase("\U0001F600", "\U0001F600")]
    [TestCase("-", "-")]
    public void Wenn_der_Text_nur_erlaubte_Zeichen_und_ein_sichtbares_traegt_dann_kommt_er_in_NFC_und_getrimmt_zurueck(string roh, string erwartet)
    {
        var text = Einzeiler.Pruefe(roh);

        Assert.That(text, Is.EqualTo(erwartet));
    }

    // Der Testadapter ersetzt U+FFFE in Testdaten (wie ein einzelnes Surrogat), daher entsteht der Text erst im Test.
    [Test]
    public void Wenn_der_Text_das_Nichtzeichen_U_FFFE_traegt_dann_wird_er_angenommen_und_in_NFC_gebracht()
    {
        const char nz = (char)0xFFFE;
        (string Roh, string Erwartet)[] faelle =
        [
            ("a" + nz, "a" + nz),
            (nz + "Alpha", nz + "Alpha"),
            ("Cafe\u0301" + nz, "Caf\u00E9" + nz),
            ("e\u0301" + nz + "e\u0301", "\u00E9" + nz + "\u00E9"),
            ("a\U0001FFFEb", "a\U0001FFFEb"),
        ];

        var urteile = faelle.Select(fall => Einzeiler.Pruefe(fall.Roh)).ToArray();

        Assert.That(urteile, Is.EqualTo(faelle.Select(fall => fall.Erwartet).ToArray()));
    }

    [Test]
    public void Wenn_der_Text_nur_das_Nichtzeichen_U_FFFE_traegt_dann_ist_er_ungueltig()
    {
        Assert.That(Einzeiler.Pruefe(((char)0xFFFE).ToString()), Is.Null);
    }

    // Klasse „die Normalisierung wirft“: ICU wirft für U+FFFE, nicht für U+FFFF; nur eine Abtastung über alle Skalarwerte deckt das.
    [Test]
    public void Wenn_ein_beliebiges_Zeichen_mittig_oder_am_Rand_steht_dann_wirft_die_Pruefung_nie()
    {
        var wirfte = new List<string>();
        for (var wert = 0; wert <= 0x10FFFF; wert++)
        {
            var istSurrogat = wert is >= 0xD800 and <= 0xDFFF;
            if (istSurrogat)
            {
                continue;
            }

            var zeichen = char.ConvertFromUtf32(wert);
            foreach (var text in new[] { "a" + zeichen + "b", zeichen + "Alpha", "Cafe\u0301" + zeichen, zeichen })
            {
                try
                {
                    Einzeiler.Pruefe(text);
                }
                catch (Exception fehler)
                {
                    wirfte.Add($"U+{wert:X4}: {fehler.GetType().Name}");
                }
            }
        }

        Assert.That(wirfte, Is.Empty);
    }
}
