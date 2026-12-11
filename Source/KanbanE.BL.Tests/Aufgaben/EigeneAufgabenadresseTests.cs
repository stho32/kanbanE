using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Tests.Aufgaben;

[TestFixture]
public sealed class EigeneAufgabenadresseTests
{
    [TestCase("altsystem#1", "altsystem", 1L)]
    [TestCase("alte-entwicklung#9223372036854775807", "alte-entwicklung", long.MaxValue)]
    public void Wenn_Kreis_und_Nummer_gueltig_sind_dann_werden_sie_getrennt(string eingabe, string kreis, long nummer)
    {
        Assert.That(EigeneAufgabenadresse.Aus(eingabe), Is.EqualTo(new EigeneAufgabenadresse(kreis, nummer)));
    }

    [TestCase("altsystem#0")]
    [TestCase("altsystem#01")]
    [TestCase("altsystem#-1")]
    [TestCase("altsystem#9223372036854775808")]
    [TestCase("altsystem#１")]
    [TestCase("altsystem#1\0")]
    [TestCase(" altsystem#1")]
    [TestCase("Altsystem#1")]
    [TestCase("altsystem#1#2")]
    [TestCase("altsystem#")]
    public void Wenn_die_Anzeige_nicht_der_Adressform_entspricht_dann_wird_sie_nicht_aufgeloest(string eingabe)
    {
        Assert.That(EigeneAufgabenadresse.Aus(eingabe), Is.Null);
    }
}
