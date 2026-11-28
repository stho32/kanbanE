using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Tests.Datenzugriff;

[TestFixture]
[Category("I0002")]
public class VerbindungsgeheimnisseTests
{
    [Test]
    public void Wenn_die_Verbindungszeichenfolge_ein_Passwort_hat_dann_sind_Zeichenfolge_und_Passwort_Geheimnisse()
    {
        const string verbindung = "Server=db,1433;User Id=u;Password=Geheim-77";

        var geheimnisse = Verbindungsgeheimnisse.Aus(verbindung);

        Assert.That(geheimnisse, Is.EquivalentTo(new[] { verbindung, "Geheim-77" }));
    }

    [TestCase("Server=db,1433;Integrated Security=true")]
    [TestCase("Connect Timeout=abc;Password=Geheim-77")]
    [TestCase("kein gültiges ===")]
    public void Wenn_die_Verbindungszeichenfolge_kein_lesbares_Passwort_hat_dann_ist_nur_sie_selbst_ein_Geheimnis(string verbindung)
    {
        var geheimnisse = Verbindungsgeheimnisse.Aus(verbindung);

        Assert.That(geheimnisse, Is.EqualTo(new[] { verbindung }));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Wenn_die_Verbindungszeichenfolge_leer_ist_dann_gibt_es_keine_Geheimnisse(string verbindung)
    {
        Assert.That(Verbindungsgeheimnisse.Aus(verbindung), Is.Empty);
    }
}
