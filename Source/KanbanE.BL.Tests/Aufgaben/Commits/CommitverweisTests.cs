using KanbanE.BL.Aufgaben.Commits;

namespace KanbanE.BL.Tests.Aufgaben.Commits;

// B1398 (R00138, Angriffsmatrix I0122 F1–F5, D1, D2, J7): die Formregel in C# ist dieselbe wie der CHECK der Tabelle (F6 prüft die Datenbank).
[TestFixture]
public sealed class CommitverweisTests
{
    [TestCase("kd:3f2a9c1", "kd", "3f2a9c1")]
    [TestCase("gw:9c6b91f", "gw", "9c6b91f")]
    [TestCase("kd:1234567", "kd", "1234567")]
    [TestCase("kd:abcdefa", "kd", "abcdefa")]
    [TestCase("abcdefgh:3f2a9c1d44e0", "abcdefgh", "3f2a9c1d44e0")]
    public void Wenn_das_Element_Kuerzel_und_Hash_hat_dann_trennt_die_Regel_am_ersten_Doppelpunkt(string element, string kuerzel, string hash)
    {
        var verweis = Commitverweis.Pruefe(element);

        Assert.That(verweis, Is.EqualTo(new Commitverweis(kuerzel, hash)));
    }

    [Test]
    public void Wenn_der_Hash_genau_7_oder_64_Zeichen_hat_dann_gilt_er_und_bleibt_wie_er_kam()
    {
        var kurz = new string('a', 7);
        var lang = string.Concat(Enumerable.Repeat("0f", 32));

        Assert.That(Commitverweis.Pruefe("kd:" + kurz)!.Hash, Is.EqualTo(kurz));
        Assert.That(Commitverweis.Pruefe("kd:" + lang)!.Hash, Is.EqualTo(lang));
        Assert.That(lang, Has.Length.EqualTo(64));
    }

    public static IEnumerable<string> UngueltigeElemente()
    {
        yield return "kd:3f2a9c1\n";
        yield return "kd:3f2a9c1\r\n";
        yield return "kd:3f2a9c1 ";
        yield return "kd: 3f2a9c1";
        yield return " kd:3f2a9c1";
        yield return "kd:3f2a9c1\t";
        yield return "kd:3f2a9c1\u0000";
        yield return "kd:3f2a9c1 ";
        yield return "kd:3f2a9c1​";
        yield return "kd:3F2A9C1";
        yield return "kd:3f2a9C1";
        yield return "kd:3f2a9c";
        yield return "kd:" + new string('a', 6);
        yield return "kd:" + new string('a', 65);
        yield return "kd:3f2a9cg";
        yield return "kd:3f2a9c1-";
        yield return "kd:0x3f2a9c1";
        yield return "kd:３3f2a9c1";
        yield return "kd:٣f2a9c1";
        yield return "kd:3f2a9cl";
        yield return "kd:3f2a9c1:ab";
        yield return ":3f2a9c1";
        yield return "kd:";
        yield return "kd";
        yield return "kd3f2a9c1";
        yield return "kd::3f2a9c1";
        yield return "kd:kd:3f2a9c1";
        yield return "kd：3f2a9c1";
        yield return "kd∶3f2a9c1";
        yield return "";
        yield return "KD:3f2a9c1";
        yield return "K D:3f2a9c1";
        yield return "kd :3f2a9c1";
        yield return "kd\n:3f2a9c1";
        yield return "kd\u0000:3f2a9c1";
        yield return "ｋｄ:3f2a9c1";
        yield return "k٣:3f2a9c1";
        yield return "K:3f2a9c1";
        yield return "ı:3f2a9c1";
        yield return "abcdefghi:3f2a9c1";
        yield return "kd-1:3f2a9c1";
        yield return "kd.:3f2a9c1";
        yield return "k'd:3f2a9c1";
        yield return "kd'; DROP TABLE dbo.Anwendung;--:3f2a9c1";
        yield return "kd%:3f2a9c1";
        yield return "kd_:3f2a9c1";
        yield return "[kd]:3f2a9c1";
        yield return "kd:" + new string('a', 60000);
        yield return new string('k', 1000);
    }

    [TestCaseSource(nameof(UngueltigeElemente))]
    public void Wenn_das_Element_die_Form_verletzt_dann_ist_es_ungueltig_und_nie_getrimmt_oder_gefaltet(string element)
    {
        Assert.That(Commitverweis.Pruefe(element), Is.Null);
    }

    [Test]
    public void Wenn_Leerraum_Steuer_oder_Formatzeichen_an_Kuerzel_oder_Hash_stehen_dann_ist_das_Element_ungueltig()
    {
        var zeichen = Enumerable.Range(0, 0x3000 + 1)
            .Where(code => code is < 0xD800 or > 0xDFFF)
            .Select(code => char.ConvertFromUtf32(code))
            .Where(text => char.IsWhiteSpace(text, 0) || char.GetUnicodeCategory(text, 0) is System.Globalization.UnicodeCategory.Control
                or System.Globalization.UnicodeCategory.Format)
            .ToList();
        Assert.That(zeichen, Has.Count.GreaterThan(30), "Positivkontrolle: die Tabelle ist nicht leer");

        foreach (var einzel in zeichen)
        {
            var elemente = new[] { einzel + "kd:3f2a9c1", "k" + einzel + "d:3f2a9c1", "kd" + einzel + ":3f2a9c1", "kd:" + einzel + "3f2a9c1",
                "kd:3f2a" + einzel + "9c1", "kd:3f2a9c1" + einzel };
            foreach (var element in elemente)
            {
                Assert.That(Commitverweis.Pruefe(element), Is.Null, $"U+{(int)einzel[0]:X4} in {element.Length} Zeichen");
            }
        }
    }

    [Test]
    public void Wenn_die_Pruefung_ungueltig_ist_dann_kostet_sie_keine_Zeit_je_Element_ueber_der_Laengengrenze()
    {
        Assert.That(Commitverweis.Pruefe("kd:" + new string('a', 74)), Is.Null);
        Assert.That(Commitverweis.Pruefe("kd:" + new string('a', 64)), Is.Not.Null, "Positivkontrolle: 3 + 64 Zeichen gelten");
    }

    public static IEnumerable<TestCaseData> Paare()
    {
        yield return new TestCaseData(1, "3f2a9c1", 1, "3f2a9c1d44e0", true).SetName("Kurz_deckt_lang");
        yield return new TestCaseData(1, "3f2a9c1d44e0", 1, "3f2a9c1", true).SetName("Lang_deckt_kurz");
        yield return new TestCaseData(1, "3f2a9c1", 1, "3f2a9c1", true).SetName("Gleich_deckt");
        yield return new TestCaseData(1, "3f2a9c1", 2, "3f2a9c1", false).SetName("Andere_Anwendung_deckt_nie");
        yield return new TestCaseData(1, "3f2a9c1", 2, "3f2a9c1d44e0", false).SetName("Andere_Anwendung_mit_Praefix_deckt_nie");
        yield return new TestCaseData(1, "3f2a9c1", 1, "3f2a9c2", false).SetName("Verschiedene_Hashes_decken_nicht");
        yield return new TestCaseData(1, "a3f2a9c1", 1, "3f2a9c1d", false).SetName("Kein_Praefix_am_Ende_oder_in_der_Mitte");
    }

    [TestCaseSource(nameof(Paare))]
    public void Wenn_zwei_Zeilen_verglichen_werden_dann_deckt_nur_ein_Praefix_derselben_Anwendung_in_beide_Richtungen(
        int anwendungA, string hashA, int anwendungB, string hashB, bool erwartet)
    {
        var a = new Commitzeile(anwendungA, hashA);
        var b = new Commitzeile(anwendungB, hashB);

        Assert.That(a.Deckt(b), Is.EqualTo(erwartet));
        Assert.That(b.Deckt(a), Is.EqualTo(erwartet));
    }
}
