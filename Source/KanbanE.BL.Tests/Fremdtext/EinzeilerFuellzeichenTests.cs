using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Tests.Fremdtext;

// R00081 K1, K8 (B0799): Angriffsmatrix F0020, Zeilen A1–A11, B1–B4, C1–C3, A9, D7 (Länge) und H4 (Arbeit) an der Einzeilerregel.
// Beispielzeichen stehen nur als Escape; die fünf Füllzeichen laufen als „X“, ZWJ und ZWNJ als „V“ durch jede Zeile.
[TestFixture]
public sealed class EinzeilerFuellzeichenTests
{
    private const string Zwj = "\u200D";
    private const string Zwnj = "\u200C";

    public static ImmutableArray<string> Fuellzeichen { get; } = ["\u115F", "\u1160", "\u3164", "\uFFA0", "\u2800"];

    public static ImmutableArray<string> Verbinder { get; } = [Zwj, Zwnj];

    // Die feste Liste ignorierbarer Kombinationszeichen (R00081): U+034F, U+17B4/17B5, U+180B–180D, U+180F, U+FE00–FE0F, U+E0100–E01EF.
    public static ImmutableArray<string> Kombinationszeichen { get; } = Folge(0x034F, 0x034F).Concat(Folge(0x17B4, 0x17B5)).Concat(Folge(0x180B, 0x180D))
        .Concat(Folge(0x180F, 0x180F)).Concat(Folge(0xFE00, 0xFE0F)).Concat(Folge(0xE0100, 0xE01EF)).ToImmutableArray();

    private static IEnumerable<string> Folge(int von, int bis) => Enumerable.Range(von, bis - von + 1).Select(char.ConvertFromUtf32);

    [Test]
    public void A1_Wenn_nur_ein_Fuellzeichen_mit_Leerraum_dasteht_dann_ist_der_Text_ungueltig([ValueSource(nameof(Fuellzeichen))] string x)
    {
        string[] faelle = [x, x + x, " " + x + " ", "\u3000" + x + "\u00A0"];

        var urteile = faelle.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(urteile, Is.All.Null, "je X: X, XX, ' X ', U+3000 X U+00A0");
    }

    [Test]
    public void A2_Wenn_alle_fuenf_Fuellzeichen_oder_eine_Mischung_mit_Leerraum_dastehen_dann_ist_der_Text_ungueltig()
    {
        Assert.That(Einzeiler.Pruefe("\u115F\u1160\u3164\uFFA0\u2800"), Is.Null);
        Assert.That(Einzeiler.Pruefe(" \u3164 \u2800 \u00A0 \u3000 \u115F "), Is.Null);
    }

    [Test]
    public void A3_Wenn_ein_Fuellzeichen_am_Rand_steht_dann_wird_der_Rand_gekuerzt([ValueSource(nameof(Fuellzeichen))] string x)
    {
        string[] faelle = ["Alpha" + x, x + "Alpha", " " + x + " Alpha " + x + " ", x + x + "Alpha" + x + x];

        var urteile = faelle.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(urteile, Is.All.EqualTo("Alpha"), "je X: AlphaX, XAlpha, ' X Alpha X ', XXAlphaXX");
    }

    [TestCase(" \u3164 \u2800Alpha\uFFA0 \u115F ", "Alpha")]
    [TestCase("\u3000\u3164Alpha\uFFA0\u3000", "Alpha")]
    [TestCase("\u00A0\u3164Alpha", "Alpha")]
    [TestCase("\u3164\u3164\u3164x\u3164", "x")]
    public void A4_Wenn_der_Rand_aus_Leerraum_und_Fuellzeichen_gemischt_ist_dann_faellt_er_bis_zum_Fixpunkt_weg(string roh, string erwartet)
    {
        Assert.That(Einzeiler.Pruefe(roh), Is.EqualTo(erwartet));
    }

    [Test]
    public void A5_Wenn_ein_Fuellzeichen_in_der_Mitte_steht_dann_bleibt_der_Text_unveraendert([ValueSource(nameof(Fuellzeichen))] string x)
    {
        string[] faelle = ["Al" + x + "pha", "Al " + x + " pha"];

        var urteile = faelle.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(urteile, Is.EqualTo(faelle));
    }

    [Test]
    public void A5_Wenn_Braille_Zeichen_ein_Leerzeichen_umschliessen_dann_bleibt_die_Blindenschrift_unveraendert()
    {
        Assert.That(Einzeiler.Pruefe("\u2801\u2800\u2803 Blindenschrift"), Is.EqualTo("\u2801\u2800\u2803 Blindenschrift"));
    }

    [TestCase("Alpha", "Alpha")]
    [TestCase("\uAC00\uB098", "\uAC00\uB098")]
    [TestCase("\u1100\u1161", "\uAC00")]
    public void A6_Wenn_der_Text_sichtbare_koreanische_Zeichen_oder_ein_Jamo_Paar_ohne_Fueller_traegt_dann_ist_er_gueltig(string roh, string erwartet)
    {
        Assert.That(Einzeiler.Pruefe(roh), Is.EqualTo(erwartet));
    }

    [TestCase("\u1100\u1160", "\u1100")]
    [TestCase("\u115F\u1161", "\u1161")]
    public void A7_Wenn_eine_Jamo_Folge_am_Rand_einen_Fueller_traegt_dann_wird_er_wortgetreu_gekuerzt(string roh, string erwartet)
    {
        Assert.That(Einzeiler.Pruefe(roh), Is.EqualTo(erwartet));
    }

    [TestCase("\u3164\u0007")]
    [TestCase("\u3164\u202E")]
    [TestCase("Alpha\u3164\u200B")]
    [TestCase("\u2800\u0000")]
    [TestCase("Alpha\u2800\u2028")]
    [TestCase("Alpha\u3164\t")]
    [TestCase("\n\u3164Alpha")]
    [TestCase("\u2800\u0085Alpha")]
    public void A8_Wenn_ein_Verbotenes_hinter_einem_Fuellzeichen_steht_dann_versteckt_der_Trim_es_nicht(string roh)
    {
        Assert.That(Einzeiler.Pruefe(roh), Is.Null);
    }

    [Test]
    public void A9_Wenn_ein_gueltiger_Wert_erneut_geprueft_wird_dann_ist_das_Ergebnis_derselbe_Wert([ValueSource(nameof(Fuellzeichen))] string x)
    {
        string[] faelle =
        [
            x + "Alpha" + x, " " + x + " Alpha " + x + " ", "Al" + x + "pha", x + x + "Alpha" + x + x, "Cafe\u0301" + x, x + "\u1100\u1161",
            "Alpha" + x + "\u0301", "\u2764\uFE0F" + x, x + "a" + Zwj + "b", "\U0001F468" + Zwj + "\U0001F469" + x, "x\u034F" + x
        ];

        var erste = faelle.Select(Einzeiler.Pruefe).ToArray();
        var zweite = erste.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(erste, Is.All.Not.Null);
        Assert.That(zweite, Is.EqualTo(erste));
    }

    [Test]
    public void A10_Wenn_hinter_einem_Fuellzeichen_nur_ein_Kombinationszeichen_steht_dann_ist_der_Text_ungueltig([ValueSource(nameof(Fuellzeichen))] string x)
    {
        string[] faelle = [x + "\u0301", " " + x + "\u0301 ", "\u0301", "\u0301" + x, "\u0301" + x + "\u0301"];

        var urteile = faelle.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(urteile, Is.All.Null);
    }

    [TestCase("Cafe\u0301", "Caf\u00E9")]
    [TestCase("\u0915\u093F", "\u0915\u093F")]
    [TestCase("\u2764\uFE0F", "\u2764\uFE0F")]
    [TestCase("1\uFE0F\u20E3", "1\uFE0F\u20E3")]
    public void A11_Wenn_ein_Kombinationszeichen_an_einem_sichtbaren_Zeichen_haengt_dann_frisst_der_Trim_es_nicht(string roh, string erwartet)
    {
        Assert.That(Einzeiler.Pruefe(roh), Is.EqualTo(erwartet));
    }

    [Test]
    public void B1_Wenn_ein_Verbinder_neben_einem_Fuellzeichen_steht_dann_ist_der_Text_ungueltig(
        [ValueSource(nameof(Fuellzeichen))] string x, [ValueSource(nameof(Verbinder))] string v)
    {
        string[] faelle = [x + v + "Alpha", "Alpha" + v + x, "Al" + x + v + "pha", "Al" + v + x + "pha", x + v + x, "x" + v + x + v + "y"];

        var urteile = faelle.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(urteile, Is.All.Null, "XVAlpha, AlphaVX, AlXVpha, AlVXpha, XVX, xVXVy");
    }

    // Eigenschaft über alle Folgen bis Länge 6 aus acht Zeichen (299 592 Folgen): ein angenommener Wert beginnt und endet nie mit einem
    // Verbinder, ist idempotent und trägt ein sichtbares Zeichen. Der Mutant „Füllzeichen zählt als Träger“ verletzt sie 19 176-mal.
    [Test]
    public void B2_Wenn_beliebige_Folgen_aus_Fuellzeichen_Verbindern_und_Kombinationszeichen_geprueft_werden_dann_gilt_die_Eigenschaft_fuer_alle()
    {
        string[] alphabet = ["a", "\u3164", "\u2800", " ", Zwj, Zwnj, "\u034F", "\u0301"];
        var verstoesse = new List<string>();
        var anzahl = 0;

        void Probiere(string folge, int laenge)
        {
            anzahl++;
            var urteil = Einzeiler.Pruefe(folge);
            if (urteil is not null)
            {
                var verbinderAmRand = urteil.StartsWith(Zwj, StringComparison.Ordinal) || urteil.StartsWith(Zwnj, StringComparison.Ordinal)
                    || urteil.EndsWith(Zwj, StringComparison.Ordinal) || urteil.EndsWith(Zwnj, StringComparison.Ordinal);
                var hatNichtsSichtbares = !urteil.EnumerateRunes().Any(Zeichenklasse.IstSichtbar);
                var istNichtIdempotent = Einzeiler.Pruefe(urteil) != urteil;
                if (verbinderAmRand || hatNichtsSichtbares || istNichtIdempotent)
                {
                    verstoesse.Add($"{Escape(folge)} -> {Escape(urteil)} (Rand {verbinderAmRand}, unsichtbar {hatNichtsSichtbares}, nicht idempotent {istNichtIdempotent})");
                }
            }

            if (laenge == 6)
            {
                return;
            }

            foreach (var zeichen in alphabet)
            {
                Probiere(folge + zeichen, laenge + 1);
            }
        }

        foreach (var zeichen in alphabet)
        {
            Probiere(zeichen, 1);
        }

        Assert.That(anzahl, Is.EqualTo(299_592));
        Assert.That(verstoesse, Is.Empty, $"{verstoesse.Count} Verstöße, erste: {string.Join(" | ", verstoesse.Take(5))}");
    }

    [Test]
    public void B3_Wenn_ein_Verbinder_zwischen_sichtbaren_Zeichen_steht_dann_bleibt_er()
    {
        string[] faelle =
        [
            "\U0001F468" + Zwj + "\U0001F469", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645", "a" + Zwj + "b", "x" + Zwnj + "\uAC00"
        ];

        var urteile = faelle.Select(Einzeiler.Pruefe).ToArray();

        Assert.That(urteile, Is.EqualTo(faelle));
    }

    [Test]
    public void B4_Wenn_ein_Verbinder_neben_Leerraum_steht_dann_ist_der_Text_ungueltig()
    {
        Assert.That(Einzeiler.Pruefe("a" + Zwj + " b"), Is.Null);
    }

    [Test]
    public void C1_Wenn_ein_ignorierbares_Kombinationszeichen_ohne_tragendes_Zeichen_davor_steht_dann_ist_der_Text_ungueltig(
        [ValueSource(nameof(Kombinationszeichen))] string k)
    {
        string[] faelle =
        [
            "Alpha\u3164" + k, k + "\u3164Alpha", k + "Alpha", "Alpha " + k, "Alpha" + k + k, "x" + Zwj + k, k, " " + k, "\u2800" + k + "a"
        ];

        var angenommen = faelle.Where(fall => Einzeiler.Pruefe(fall) is not null).Select(Escape).ToArray();

        Assert.That(angenommen, Is.Empty);
    }

    [TestCase("\u2764\uFE0F", "\u2764\uFE0F")]
    [TestCase("\u1820\u180B", "\u1820\u180B")]
    [TestCase("Alpha\u034F", "Alpha\u034F")]
    [TestCase("\u2764\uFE0F\u200D\U0001F525", "\u2764\uFE0F\u200D\U0001F525")]
    public void C2_Wenn_das_Kombinationszeichen_hinter_einem_tragenden_Zeichen_steht_dann_bleibt_es(string roh, string erwartet)
    {
        Assert.That(Einzeiler.Pruefe(roh), Is.EqualTo(erwartet));
    }

    // K8, erste Tabelle: je Zeichen Y der Liste die sechs Zellen.
    [Test]
    public void K8_Wenn_ein_Kombinationszeichen_der_Liste_an_der_Stelle_steht_dann_gilt_die_Tabelle([ValueSource(nameof(Kombinationszeichen))] string y)
    {
        var ungueltig = new[] { y, y + "Alpha", "Alpha " + y, "Alpha\u3164" + y }.Where(fall => Einzeiler.Pruefe(fall) is not null).Select(Escape).ToArray();
        var unveraendert = new[] { "Alpha" + y, "\u2764" + y }.Where(fall => Einzeiler.Pruefe(fall) != fall).Select(Escape).ToArray();

        Assert.That((ungueltig, unveraendert), Is.EqualTo((Array.Empty<string>(), Array.Empty<string>())), "allein, Anfang, nach Leerraum, nach Füllzeichen; hinter Alpha, hinter Emoji");
    }

    // K8, zweite Tabelle (PO Zeile 184): Folgen mit Verbinder und mehreren Kombinationszeichen.
    [TestCase("\u2764\uFE0F\u200D\U0001F525", "\u2764\uFE0F\u200D\U0001F525")]
    [TestCase("\u2764\uFE0F", "\u2764\uFE0F")]
    [TestCase("x\u200D\u034F", null)]
    [TestCase("Alpha\u034F\u034F", null)]
    [TestCase("\uFE0F\u200D\U0001F525", null)]
    public void K8_Wenn_eine_Folge_mit_Verbinder_und_Kombinationszeichen_geprueft_wird_dann_gilt_die_zweite_Tabelle(string roh, string? erwartet)
    {
        Assert.That(Einzeiler.Pruefe(roh), Is.EqualTo(erwartet));
    }

    [Test]
    public void C2_Wenn_jedes_Kombinationszeichen_der_Liste_hinter_einem_tragenden_Zeichen_steht_dann_ist_der_Text_gueltig()
    {
        var abgewiesen = Kombinationszeichen.Select(k => "a" + k).Where(text => Einzeiler.Pruefe(text) != text).Select(Escape).ToArray();

        Assert.That(abgewiesen, Is.Empty);
    }

    [Test]
    public void C3_Wenn_hinter_einem_Fuellzeichen_ein_sichtbares_Kombinationszeichen_steht_dann_bleibt_der_Wert_unveraendert()
    {
        Assert.That(Einzeiler.Pruefe("Alpha\u3164\u0301"), Is.EqualTo("Alpha\u3164\u0301"));
    }

    // D7 (Q6): die Länge zählt den gespeicherten Wert, also nach dem Trim.
    [Test]
    public void D7_Wenn_ein_Wert_an_der_Laengengrenze_Fuellzeichen_am_Rand_traegt_dann_zaehlt_die_Speicherform([ValueSource(nameof(Fuellzeichen))] string x)
    {
        var an = Einzeiler.Pruefe(new string('x', 60) + x)!;
        var darueber = Einzeiler.Pruefe(new string('x', 61) + x)!;

        Assert.That((an.Length, Einzeiler.IstLaenger(an, 60), Einzeiler.IstLaenger(darueber, 60)), Is.EqualTo((60, false, true)));
    }

    // H4: ein Durchlauf je Rand, nicht ein Neuaufbau der Zeichenkette je Zeichen. Quadratisch wären 300 000 Zeichen etwa 45 Milliarden Kopien.
    [TestCase(true)]
    [TestCase(false)]
    public void H4_Wenn_der_Rand_aus_sehr_vielen_Fuellzeichen_besteht_dann_laeuft_die_Kuerzung_in_einem_Durchlauf(bool vorn)
    {
        var fueller = new string('\u3164', 300_000);
        var roh = vorn ? fueller + "x" : "x" + fueller;
        var uhr = Stopwatch.StartNew();

        var urteil = Einzeiler.Pruefe(roh);

        uhr.Stop();
        Assert.That(urteil, Is.EqualTo("x"));
        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(4)), "linear: wenige Millisekunden; quadratisch: Minuten");
    }

    private static string Escape(string text)
    {
        var aus = new StringBuilder();
        foreach (var zeichen in text.EnumerateRunes())
        {
            aus.Append(zeichen.Value is >= 0x21 and <= 0x7E ? zeichen.ToString() : $"\\u{zeichen.Value:X4}");
        }

        return aus.ToString();
    }
}
