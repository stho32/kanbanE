using KanbanE.BL.Start;

namespace KanbanE.BL.Tests.Start;

[TestFixture]
public sealed class SonderlaufTests
{
    [TestCase("--stammzertifikat", "x.pem")]
    [TestCase("--konfiguration", "k.json", "--stammzertifikat", "x.pem")]
    [TestCase("--stammzertifikat", "x.pem", "--konfiguration", "k.json")]
    public void Wenn_der_Befehl_ein_Ziel_hat_dann_wird_das_Ziel_erkannt(params string[] argumente)
    {
        var ziel = Sonderlauf.ErmittleStammzertifikatziel(argumente);

        Assert.That(ziel, Is.EqualTo("x.pem"));
    }

    [TestCase("--stammzertifikat")]
    [TestCase("--stammzertifikat", "")]
    [TestCase("--stammzertifikat", "--konfiguration", "k.json")]
    [TestCase("--stammzertifikat", "a.pem", "--stammzertifikat", "b.pem")]
    public void Wenn_der_Befehl_unvollstaendig_oder_doppelt_ist_dann_wird_der_Start_verweigert(params string[] argumente)
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => Sonderlauf.ErmittleStammzertifikatziel(argumente));

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain("--stammzertifikat"));
    }

    [Test]
    public void Wenn_der_Befehl_fehlt_dann_bleibt_es_beim_Serverlauf()
    {
        var ziel = Sonderlauf.ErmittleStammzertifikatziel(["--konfiguration", "k.json"]);

        Assert.That(ziel, Is.Null);
    }
}
