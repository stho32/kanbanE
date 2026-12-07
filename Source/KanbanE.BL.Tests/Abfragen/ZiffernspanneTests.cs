using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Tests.Abfragen;

public sealed class ZiffernspanneTests
{
    [TestCase(null, 40L)]
    [TestCase("1", 1L)]
    [TestCase("100", 100L)]
    public void Wenn_die_Zahl_in_der_Spanne_liegt_oder_fehlt_dann_gilt_sie_oder_die_Vorgabe(string? text, long erwartet)
    {
        var wert = new Abfragewert(text, false);

        Assert.That(Ziffernspanne.Lies(wert, 40, 1, 100), Is.EqualTo(erwartet));
    }

    [TestCase("")]
    [TestCase("101")]
    [TestCase("0")]
    [TestCase("01")]
    [TestCase("+1")]
    [TestCase("-1")]
    [TestCase(" 1")]
    [TestCase("1.0")]
    [TestCase("1e3")]
    [TestCase("\u0661")]
    [TestCase("1\0")]
    [TestCase("9223372036854775808")]
    public void Wenn_die_Zahl_nicht_kanonisch_oder_ausserhalb_der_Spanne_ist_dann_wird_sie_abgewiesen(string text)
    {
        var wert = Abfragewert.Aus([text]);

        Assert.That(Ziffernspanne.Lies(wert, 40, 1, 100), Is.Null);
    }

    [Test]
    public void Wenn_Zahlen_mehrfach_kommen_dann_gilt_nicht_die_Vorgabe()
    {
        var wert = Abfragewert.Aus(["1", "1"]);

        Assert.That(Ziffernspanne.Lies(wert, 40, 1, 100), Is.Null);
    }

    [Test]
    public void Wenn_Null_und_LongMax_in_der_Spanne_liegen_dann_gilt_nur_ihre_kanonische_Schreibweise()
    {
        Assert.That(Ziffernspanne.Lies(Abfragewert.Aus(["0"]), 50, 0, 200), Is.EqualTo(0L));
        Assert.That(Ziffernspanne.Lies(Abfragewert.Aus(["00"]), 50, 0, 200), Is.Null);
        Assert.That(Ziffernspanne.Lies(Abfragewert.Aus(["9223372036854775807"]), 1, 1, long.MaxValue),
            Is.EqualTo(long.MaxValue));
        Assert.That(Ziffernspanne.Lies(Abfragewert.Aus(["9223372036854775808"]), 1, 1, long.MaxValue),
            Is.Null);
    }

    [Test]
    public void Wenn_kein_ein_oder_zwei_Werte_ankommen_dann_bleiben_diese_Faelle_verschieden()
    {
        Assert.That(Abfragewert.Aus([]), Is.EqualTo(new Abfragewert(null, false)));
        Assert.That(Abfragewert.Aus([""]), Is.EqualTo(new Abfragewert("", false)));
        Assert.That(Abfragewert.Aus(["a", "b"]), Is.EqualTo(new Abfragewert(null, true)));
    }
}
