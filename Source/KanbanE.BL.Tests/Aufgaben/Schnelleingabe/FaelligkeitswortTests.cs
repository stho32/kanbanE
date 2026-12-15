using KanbanE.BL.Aufgaben.Schnelleingabe;

namespace KanbanE.BL.Tests.Aufgaben.Schnelleingabe;

[TestFixture]
public sealed class FaelligkeitswortTests
{
    private static readonly DateOnly Dienstag = new(2026, 12, 15);

    [TestCase("heute", "2026-12-15")]
    [TestCase("morgen", "2026-12-16")]
    [TestCase("Morgen", "2026-12-16")]
    [TestCase("MORGEN", "2026-12-16")]
    [TestCase("übermorgen", "2026-12-17")]
    [TestCase("uebermorgen", "2026-12-17")]
    [TestCase("ÜBERMORGEN", "2026-12-17")]
    [TestCase("UEBERMORGEN", "2026-12-17")]
    [TestCase("+1", "2026-12-16")]
    [TestCase("+007", "2026-12-22")]
    [TestCase("+3650", "2036-12-12")]
    [TestCase("2026-12-31", "2026-12-31")]
    [TestCase("31.12.2026", "2026-12-31")]
    [TestCase("20.12.", "2026-12-20")]
    [TestCase("15.12.", "2026-12-15")]
    [TestCase("10.12.", "2027-12-10")]
    [TestCase("01.01.", "2027-01-01")]
    public void Wenn_das_Datumswort_lesbar_ist_dann_ist_es_der_Kalendertag(string wort, string erwartet)
    {
        Assert.That(Faelligkeitswort.Lies(wort, Dienstag), Is.EqualTo(DateOnly.FromDateTime(DateTime.Parse(erwartet, System.Globalization.CultureInfo.InvariantCulture))));
    }

    [TestCase("+0")]
    [TestCase("+3651")]
    [TestCase("+-1")]
    [TestCase("+1e3")]
    [TestCase("+ 5")]
    [TestCase("+99999999999")]
    [TestCase("+٣")]
    [TestCase("+０５")]
    [TestCase("+")]
    [TestCase("29.02.")]
    [TestCase("31.02.")]
    [TestCase("31.04.")]
    [TestCase("30.02.2028")]
    [TestCase("1.1.2027")]
    [TestCase("01.01.27")]
    [TestCase("2026-02-29")]
    [TestCase("2026-12-16T00:00")]
    [TestCase("morgen,")]
    [TestCase("gestern")]
    [TestCase("")]
    [TestCase("0000-01-01")]
    [TestCase("10000-01-01")]
    [TestCase("１５.１２.")]
    [TestCase("15.12.2026.")]
    public void Wenn_das_Datumswort_nicht_eindeutig_lesbar_ist_dann_ist_es_Text_und_nie_eine_Ausnahme(string wort)
    {
        Assert.That(Faelligkeitswort.Lies(wort, Dienstag), Is.Null);
    }

    [Test]
    public void Wenn_heute_der_15_12_2027_ist_dann_ist_der_29_02_der_29_02_2028()
    {
        Assert.That(Faelligkeitswort.Lies("29.02.", new DateOnly(2027, 12, 15)), Is.EqualTo(new DateOnly(2028, 2, 29)));
    }

    [Test]
    public void Wenn_heute_im_Januar_2027_ist_dann_ist_der_29_02_Text_weil_das_naechste_Vorkommen_nicht_besteht()
    {
        Assert.That(Faelligkeitswort.Lies("29.02.", new DateOnly(2027, 1, 15)), Is.Null);
    }

    [Test]
    public void Wenn_heute_der_29_02_2028_ist_dann_ist_der_29_02_heute_und_am_1_3_2028_erst_2032()
    {
        Assert.That(Faelligkeitswort.Lies("29.02.", new DateOnly(2028, 2, 29)), Is.EqualTo(new DateOnly(2028, 2, 29)));
        Assert.That(Faelligkeitswort.Lies("29.02.", new DateOnly(2028, 3, 1)), Is.Null, "2029 ist kein Schaltjahr");
    }

    [TestCase("2027-03-28")]
    [TestCase("2026-12-31")]
    [TestCase("2028-02-29")]
    public void Wenn_morgen_ueber_Monats_oder_Zeitumstellungstage_gelesen_wird_dann_zaehlt_ein_Kalendertag(string heuteText)
    {
        var heute = DateOnly.ParseExact(heuteText, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        Assert.That(Faelligkeitswort.Lies("morgen", heute), Is.EqualTo(heute.AddDays(1)));
        Assert.That(Faelligkeitswort.Lies("+2", heute), Is.EqualTo(heute.AddDays(2)));
    }
}
