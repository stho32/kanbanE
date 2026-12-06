using KanbanE.BL.Wege;

namespace KanbanE.BL.Tests.Wege;

[TestFixture]
public class FangwegTests
{
    [Test]
    public void Wenn_der_pfad_nur_get_kennt_und_delete_kommt_dann_ist_es_405_mit_allow_get()
    {
        var antwort = Fangweg.Entscheide("DELETE", ["GET"]);

        Assert.That(antwort.Status, Is.EqualTo(405));
        Assert.That(antwort.Fehler, Is.EqualTo("methode.nicht-erlaubt"));
        Assert.That(antwort.Erlaubt, Is.EqualTo(new[] { "GET" }));
    }

    [Test]
    public void Wenn_der_pfad_get_und_post_kennt_dann_nennt_allow_beide_in_fester_reihenfolge_ohne_doppelte()
    {
        var antwort = Fangweg.Entscheide("PUT", ["POST", "GET", "POST", "get"]);

        Assert.That(antwort.Status, Is.EqualTo(405));
        Assert.That(antwort.Erlaubt, Is.EqualTo(new[] { "GET", "POST" }));
    }

    [Test]
    public void Wenn_der_pfad_put_und_delete_kennt_dann_ist_die_reihenfolge_put_vor_delete()
    {
        var antwort = Fangweg.Entscheide("GET", ["DELETE", "PUT"]);

        Assert.That(antwort.Erlaubt, Is.EqualTo(new[] { "PUT", "DELETE" }));
    }

    [Test]
    public void Wenn_kein_weg_den_pfad_kennt_dann_ist_es_404_ohne_allow()
    {
        var antwort = Fangweg.Entscheide("GET", []);

        Assert.That(antwort.Status, Is.EqualTo(404));
        Assert.That(antwort.Fehler, Is.EqualTo("weg.unbekannt"));
        Assert.That(antwort.Erlaubt, Is.Empty);
    }

    [TestCase("head", "GET")]
    [TestCase("Options", "GET")]
    [TestCase("TRACE", "GET")]
    [TestCase("FOO", "POST")]
    public void Wenn_eine_andere_methode_kommt_dann_ist_es_405_und_allow_nennt_nie_die_anfragemethode_oder_head_oder_options(string methode, string vorhanden)
    {
        var antwort = Fangweg.Entscheide(methode, [vorhanden]);

        Assert.That(antwort.Status, Is.EqualTo(405));
        Assert.That(antwort.Erlaubt, Is.EqualTo(new[] { vorhanden }));
    }

    [Test]
    public void Wenn_die_methode_laut_routing_einen_weg_hat_dann_ist_es_nie_405()
    {
        var antwort = Fangweg.Entscheide("get", ["GET"]);

        Assert.That(antwort.Status, Is.EqualTo(404));
    }
}
