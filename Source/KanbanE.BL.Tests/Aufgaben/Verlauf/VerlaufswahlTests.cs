using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Verlauf;

namespace KanbanE.BL.Tests.Aufgaben.Verlauf;

// B1805 (R00169 K10, Angriffsmatrix I0113 E5–E7): die Form der Abfrage, vor jeder Datenbank und vor der Sicht der Aufgabe — ein Code für alle Fehler, nie eine Ausnahme.
[TestFixture]
public sealed class VerlaufswahlTests
{
    private static Dictionary<string, Abfragewert> Werte(params (string Name, string? Text)[] paare) =>
        paare.ToDictionary(paar => paar.Name, paar => new Abfragewert(paar.Text, false), StringComparer.Ordinal);

    [Test]
    public void Ohne_Parameter_gilt_limit_50_ohne_Cursor()
    {
        var wahl = Verlaufswahl.Aus(Werte());

        Assert.That(wahl, Is.EqualTo(new Verlaufswahl(50, null)));
    }

    [TestCase("1", 1)]
    [TestCase("100", 100)]
    [TestCase("50", 50)]
    public void Ein_kanonisches_limit_von_1_bis_100_ist_gueltig(string text, int erwartet)
    {
        var wahl = Verlaufswahl.Aus(Werte(("limit", text)));

        Assert.That(wahl, Is.Not.Null);
        Assert.That(wahl!.Limit, Is.EqualTo(erwartet));
    }

    [TestCase("0")]
    [TestCase("101")]
    [TestCase("-1")]
    [TestCase("+5")]
    [TestCase("05")]
    [TestCase("5.0")]
    [TestCase("5e1")]
    [TestCase("0x32")]
    [TestCase("٥")]
    [TestCase(" 5")]
    [TestCase("5 ")]
    [TestCase("")]
    [TestCase("abc")]
    [TestCase("99999999999999999999")]
    public void Ein_ungueltiges_limit_ist_null_und_wirft_nie(string text)
    {
        Assert.That(() => Verlaufswahl.Aus(Werte(("limit", text))), Throws.Nothing);
        Assert.That(Verlaufswahl.Aus(Werte(("limit", text))), Is.Null);
    }

    [Test]
    public void Ein_doppeltes_limit_ist_ungueltig()
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal) { ["limit"] = new Abfragewert(null, true) };

        Assert.That(Verlaufswahl.Aus(werte), Is.Null);
    }

    [Test]
    public void Ein_doppelter_Cursor_ist_ungueltig()
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal) { ["nach"] = new Abfragewert(null, true) };

        Assert.That(Verlaufswahl.Aus(werte), Is.Null);
    }

    [TestCase("Limit")]
    [TestCase("LIMIT")]
    [TestCase("Nach")]
    [TestCase("board")]
    [TestCase("alle")]
    [TestCase("benutzer")]
    [TestCase("limit ")]
    [TestCase("")]
    public void Ein_unbekanntes_oder_anders_geschriebenes_Feld_ist_ungueltig(string name)
    {
        Assert.That(Verlaufswahl.Aus(Werte((name, "5"))), Is.Null);
    }

    [TestCase("1.1")]
    [TestCase("0.0")]
    [TestCase("639000000000000000.12345")]
    [TestCase("3155378975999999999.9223372036854775807")]
    public void Ein_kanonischer_Cursor_ist_gueltig_und_laeuft_rund(string text)
    {
        var wahl = Verlaufswahl.Aus(Werte(("nach", text)));

        Assert.That(wahl, Is.Not.Null);
        Assert.That(wahl!.Nach!.AlsText(), Is.EqualTo(text));
    }

    [TestCase("01.1")]
    [TestCase("1.01")]
    [TestCase("+1.1")]
    [TestCase("-1.1")]
    [TestCase("1.-1")]
    [TestCase("1.")]
    [TestCase(".1")]
    [TestCase("1.1.1")]
    [TestCase("1")]
    [TestCase("9999999999999999999.1")]
    [TestCase("3155378976000000000.1")]
    [TestCase("1.9223372036854775808")]
    [TestCase("12345678901234567890.1")]
    [TestCase("٥.١")]
    [TestCase("%00")]
    [TestCase("1.1\n")]
    [TestCase(" 1.1")]
    [TestCase("")]
    [TestCase("abc")]
    [TestCase("0x1.1")]
    [TestCase("1e3.1")]
    public void Ein_nicht_kanonischer_Cursor_ist_ungueltig_und_wirft_nie(string text)
    {
        Assert.That(() => Verlaufswahl.Aus(Werte(("nach", text))), Throws.Nothing);
        Assert.That(Verlaufswahl.Aus(Werte(("nach", text))), Is.Null);
    }

    [Test]
    public void Cursor_und_limit_zusammen_werden_beide_uebernommen()
    {
        var wahl = Verlaufswahl.Aus(Werte(("limit", "2"), ("nach", "638000000000000000.7")));

        Assert.That(wahl, Is.EqualTo(new Verlaufswahl(2, new Verlaufsschranke(638000000000000000L, 7))));
    }
}
