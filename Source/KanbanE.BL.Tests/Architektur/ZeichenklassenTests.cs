using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R11 „Zeichenklassen nur im Topic Fremdtext“ (ADR-0052, X00014, R00061 K5): eine eigene Zeichenprüfung neben dem Einzeiler
// wäre eine sechste Fassung derselben Regel mit eigener Lücke.
[TestFixture]
public sealed partial class ZeichenklassenTests
{
    private const string Fremdtext = "Fremdtext";

    private static readonly (string Datei, string Grund)[] BenannteAusnahmen =
    [
        (Path.Combine("Benutzerverwaltung", "Suchtextregel.cs"), "Suchtext eines GET-Parameters, kein gespeicherter Fremdtext"),
        (Path.Combine("Personen", "Verzeichnis", "Personensuchtext.cs"), "Suchtext eines GET-Parameters, kein gespeicherter Fremdtext"),
        (Path.Combine("Abfragen", "Suchtext.cs"), "Suchtext eines GET-Parameters, kein gespeicherter Fremdtext"),
        (Path.Combine("Start", "Startausgang.cs"), "eigene Ausgaben des Programmstarts, kein Fremdtext")
    ];

    [Test]
    public void R11_Zeichenklassen_stehen_in_KanbanE_BL_nur_im_Topic_Fremdtext_und_in_den_benannten_Ausnahmen()
    {
        var quelle = Quelltext.Finde();
        var benannt = BenannteAusnahmen.Select(ausnahme => ausnahme.Datei).ToHashSet();

        var abseits = quelle.Fundstellen("KanbanE.BL", Zeichenklassenpruefung())
            .Where(fund => !IstImTopicFremdtext(fund.Datei) && !benannt.Contains(fund.Datei))
            .Select(fund => $"KanbanE.BL/{fund.Datei}:{fund.Zeile}: {fund.Text}");

        Assert.That(abseits, Is.Empty, "Zeichen über Fremdtext.Einzeiler bzw. Fremdtext.Zeichenklasse prüfen");
    }

    [Test]
    public void R11_jede_benannte_Ausnahme_hat_noch_eine_Fundstelle()
    {
        var quelle = Quelltext.Finde();
        var funde = quelle.Fundstellen("KanbanE.BL", Zeichenklassenpruefung());

        var ohneFundstelle = BenannteAusnahmen
            .Where(ausnahme => !funde.Any(fund => fund.Datei == ausnahme.Datei))
            .Select(ausnahme => $"{ausnahme.Datei} ({ausnahme.Grund})");

        Assert.That(ohneFundstelle, Is.Empty, "eine Ausnahme ohne Fundstelle gehört aus der Liste");
    }

    [TestCase("var istGueltig = !name.Any(char.IsControl);")]
    [TestCase("var steuert = Char.IsControl(zeichen);")]
    [TestCase("var steuert = Rune.IsControl(zeichen);")]
    [TestCase("var kategorie = Rune.GetUnicodeCategory(zeichen);")]
    [TestCase("var kategorie = CharUnicodeInfo.GetUnicodeCategory(zeichen);")]
    [TestCase("return kategorie is UnicodeCategory.Format;")]
    [TestCase("var bricht = zeichen is '\\u2028' or '\\u2029';")]
    [TestCase("var richtung = codepunkt.Value is >= 0x202A and <= 0x202E;")]
    [TestCase("var isolat = codepunkt.Value is >= 0x2066 and <= 0x2069;")]
    [TestCase("var isolat = zeichen == '\\u2066';")]
    [TestCase("var unsichtbar = Regex.IsMatch(text, @\"\\p{Cf}\");")]
    [TestCase("zeichen is '\\u115F'")]
    [TestCase("zeichen is '\\u1160'")]
    [TestCase("zeichen is '\\u3164'")]
    [TestCase("zeichen is '\\uFFA0'")]
    [TestCase("zeichen is '\\u2800'")]
    [TestCase("codepunkt is 0x115f")]
    [TestCase("codepunkt is 0X1160")]
    [TestCase("codepunkt is 0x003164")]
    [TestCase("codepunkt is 0xFFA0")]
    [TestCase("codepunkt is 0x2800")]
    [TestCase("zeichen is '\\u034F'")]
    [TestCase("zeichen is '\\u17B4'")]
    [TestCase("codepunkt is 0x17B4")]
    [TestCase("zeichen is '\\u17B5'")]
    [TestCase("zeichen is '\\u180B'")]
    [TestCase("zeichen is '\\u180D'")]
    [TestCase("zeichen is '\\u180F'")]
    [TestCase("zeichen is '\\uFE00'")]
    [TestCase("zeichen is '\\uFE0F'")]
    [TestCase("codepunkt is 0xFE0F")]
    [TestCase("zeichen is '\\U00003164'")]
    [TestCase("zeichen is '\\U000E0100'")]
    [TestCase("zeichen is '\\U000E01EF'")]
    [TestCase("codepunkt is 0xE0100")]
    [TestCase("codepunkt is 0xE01EF")]
    public void R11_die_Pruefung_erkennt_eine_eigene_Zeichenklasse(string zeile)
    {
        Assert.That(Zeichenklassenpruefung().IsMatch(zeile), Is.True);
    }

    [TestCase("var name = Einzeiler.Pruefe(rohname);")]
    [TestCase("var istErlaubt = Zeichenklasse.HatNurErlaubteZeichen(text);")]
    [TestCase("var istFuellzeichen = Zeichenklasse.IstFuellzeichen(zeichen);")]
    [TestCase("var istLeerraum = Rune.IsWhiteSpace(zeichen);")]
    [TestCase("var getrimmt = text.Trim();")]
    [TestCase("codepunkt = 0xE01F0;")]
    [TestCase("codepunkt = 0x31640;")]
    [TestCase("codepunkt = 0x180E;")]
    public void R11_die_Pruefung_laesst_die_Aufrufe_des_Topics_zu(string zeile)
    {
        Assert.That(Zeichenklassenpruefung().IsMatch(zeile), Is.False);
    }

    private static bool IstImTopicFremdtext(string datei) =>
        datei.StartsWith(Fremdtext + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    [GeneratedRegex("""
        \b(?:char|Char|Rune)\s*\.\s*IsControl\b | \bGetUnicodeCategory\b | \bUnicodeCategory\s*\.
        | \\u20(?:28|29|2[aAbBcCdDeE]|6[6-9]) | \b0x20(?:28|29|2[aAbBcCdDeE]|6[6-9])\b | \\p\{(?:C|Cc|Cf|Zl|Zp)\}
        | (?:\\u|\\U0000)(?i:115f|1160|3164|ffa0|2800|034f|17b[45]|180[b-df]|fe0[0-9a-f])
        | \\U000(?i:e01[0-9a-e][0-9a-f])
        | (?i:\b0x0*(?:115f|1160|3164|ffa0|2800|34f|17b[45]|180[b-df]|fe0[0-9a-f]|e01[0-9a-e][0-9a-f])[ul]{0,2}\b)
        """, RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Zeichenklassenpruefung();
}
