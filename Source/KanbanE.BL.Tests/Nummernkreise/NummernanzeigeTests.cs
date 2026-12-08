using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Tests.Nummernkreise;

// B0976 (R00100): die Anzeige entsteht beim Lesen aus Art, Kennung und Nummer; es gibt genau eine Bauform.
public sealed class NummernanzeigeTests
{
    [TestCase(Nummernkreisart.Eigen, "einkauf", 3L, "einkauf#3")]
    [TestCase(Nummernkreisart.Eigen, "num", 1L, "num#1")]
    [TestCase(Nummernkreisart.Global, "NUM", 1L, "NUM-1")]
    [TestCase(Nummernkreisart.Global, "AB12CD34", 45L, "AB12CD34-45")]
    public void Aus_baut_die_Anzeige_nach_der_Art_des_Kreises(Nummernkreisart art, string kennung, long nummer, string erwartet)
    {
        var anzeige = Nummernanzeige.Aus(art, kennung, nummer);

        Assert.That(anzeige, Is.EqualTo(erwartet));
    }

    [TestCase("eigen", Nummernkreisart.Eigen)]
    [TestCase("global", Nummernkreisart.Global)]
    public void Art_wird_aus_dem_Wert_der_Datenbank_gelesen(string wert, Nummernkreisart erwartet)
    {
        var art = Nummernkreisarten.Aus(wert);

        Assert.That(art, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_Art_unbekannt_ist_dann_wirft_das_Lesen()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Nummernkreisarten.Aus("Eigen"));
    }

    [TestCase(Nummernkreisart.Eigen, "eigen")]
    [TestCase(Nummernkreisart.Global, "global")]
    public void Wortlaut_nennt_die_Art_wie_die_API_sie_zeigt(Nummernkreisart art, string erwartet)
    {
        var wortlaut = Nummernkreisarten.Wortlaut(art);

        Assert.That(wortlaut, Is.EqualTo(erwartet));
    }
}
