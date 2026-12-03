using KanbanE.BL.Personen.Kuerzelwechsel;

namespace KanbanE.BL.Tests.Personen.Kuerzelwechsel;

// B0615 (R00052 US-3, Angriffsmatrix I0199 N1, N2, P2, P3): eine Regel für altes und neues Kürzel, keine zweite Kürzelregel.
[TestFixture]
public sealed class KuerzelwechselregelTests
{
    [TestCase("pk", "pko")]
    [TestCase("sa", "root")]
    [TestCase("7", "sieben")]
    [TestCase("a1b2c3d4", "z")]
    public void Wenn_beide_Kuerzel_die_Form_haben_und_sich_unterscheiden_dann_ist_der_Wechsel_gueltig(string alt, string neu)
    {
        Assert.That(Kuerzelwechselregel.Pruefe(alt, neu), Is.EqualTo(Kuerzelwechselpruefung.Gueltig));
    }

    [TestCase("pko")]
    [TestCase("a1b2c3d4")]
    public void Wenn_das_neue_Kuerzel_dem_bisherigen_gleicht_dann_ist_es_unveraendert(string kuerzel)
    {
        Assert.That(Kuerzelwechselregel.Pruefe(kuerzel, kuerzel), Is.EqualTo(Kuerzelwechselpruefung.NeuesGleichAltes));
    }

    [TestCase("PKO")]
    [TestCase("pko ")]
    [TestCase(" pko")]
    [TestCase("p-k")]
    [TestCase("pko\t")]
    [TestCase("pko\n")]
    [TestCase("ｐｋｏ")]
    [TestCase("pkо")]
    [TestCase("pko​")]
    [TestCase("")]
    [TestCase("pkopkopko")]
    public void Wenn_das_neue_Kuerzel_nicht_die_Form_hat_dann_ist_es_ungueltig(string neu)
    {
        Assert.That(Kuerzelwechselregel.Pruefe("pk", neu), Is.EqualTo(Kuerzelwechselpruefung.NeuesUngueltig));
    }

    [TestCase("PK")]
    [TestCase("pk ")]
    [TestCase("ｐｋ")]
    [TestCase("p%6b")]
    [TestCase("")]
    [TestCase("pkopkopko")]
    public void Wenn_das_bisherige_Kuerzel_nicht_die_Form_hat_dann_ist_die_Person_unbekannt_auch_bei_falschem_neuem(string alt)
    {
        Assert.That(Kuerzelwechselregel.Pruefe(alt, "pko"), Is.EqualTo(Kuerzelwechselpruefung.AltesUnbekannt));
        Assert.That(Kuerzelwechselregel.Pruefe(alt, "P-K"), Is.EqualTo(Kuerzelwechselpruefung.AltesUnbekannt));
    }
}
