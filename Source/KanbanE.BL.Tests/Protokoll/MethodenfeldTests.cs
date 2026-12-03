using KanbanE.BL.Protokoll;

namespace KanbanE.BL.Tests.Protokoll;

[TestFixture]
public class MethodenfeldTests
{
    [TestCase("GET", "GET")]
    [TestCase("get", "GET")]
    [TestCase("PoSt", "POST")]
    [TestCase("HEAD", "HEAD")]
    [TestCase("PUT", "PUT")]
    [TestCase("PATCH", "PATCH")]
    [TestCase("DELETE", "DELETE")]
    [TestCase("OPTIONS", "OPTIONS")]
    [TestCase("TRACE", "TRACE")]
    [TestCase("CONNECT", "CONNECT")]
    [TestCase("QUERY", "andere")]
    [TestCase("GETX", "andere")]
    [TestCase("PROPFIND", "andere")]
    [TestCase("", "andere")]
    [TestCase(null, "andere")]
    public void Wenn_eine_methode_abgebildet_wird_dann_ist_sie_eine_der_neun_bekannten_in_grossbuchstaben_oder_andere(string? methode, string erwartet)
    {
        Assert.That(Methodenfeld.Standard(methode), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_methode_6000_zeichen_hat_dann_ist_sie_andere()
    {
        Assert.That(Methodenfeld.Standard(new string('X', 6000)), Is.EqualTo("andere"));
    }

    [Test]
    public void Wenn_eine_methode_wie_eine_bekannte_beginnt_aber_laenger_ist_dann_ist_sie_andere()
    {
        Assert.That(Methodenfeld.Standard("GET" + new string('X', 5997)), Is.EqualTo("andere"));
    }
}
