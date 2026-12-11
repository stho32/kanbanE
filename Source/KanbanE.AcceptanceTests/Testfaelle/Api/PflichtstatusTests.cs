using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// B1136 (R00112 K12, Positivkontrolle): fehlt ein Pflichtstatus im Lauf, nennt die Prüfung genau diesen.
[TestFixture]
[Category("I0034")]
public class PflichtstatusTests
{
    [Test]
    public void Wenn_alle_neun_pflichtstatus_vorkommen_dann_fehlt_keiner()
    {
        var gesehen = new[] { 400, 400, 401, 403, 404, 405, 409, 413, 415, 503, 429, 408 };

        Assert.That(Pflichtstatus.Fehlende(gesehen), Is.Empty);
    }

    [TestCase(400)]
    [TestCase(401)]
    [TestCase(403)]
    [TestCase(404)]
    [TestCase(405)]
    [TestCase(409)]
    [TestCase(413)]
    [TestCase(415)]
    [TestCase(503)]
    public void Wenn_ein_pflichtstatus_nie_vorkommt_dann_nennt_die_pruefung_genau_diesen(int ausgelassen)
    {
        var gesehen = Pflichtstatus.Alle.Where(status => status != ausgelassen);

        Assert.That(Pflichtstatus.Fehlende(gesehen), Is.EqualTo(new[] { ausgelassen }));
    }

    [Test]
    public void Wenn_nur_fehler_ausserhalb_der_pflicht_vorkommen_dann_fehlen_alle_neun()
    {
        Assert.That(Pflichtstatus.Fehlende([408, 429, 200]), Is.EqualTo(new[] { 400, 401, 403, 404, 405, 409, 413, 415, 503 }));
    }
}
