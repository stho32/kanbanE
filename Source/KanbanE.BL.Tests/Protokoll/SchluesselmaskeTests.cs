using KanbanE.BL.Protokoll;

namespace KanbanE.BL.Tests.Protokoll;

[TestFixture]
public class SchluesselmaskeTests
{
    private const string Rumpf = "Ab3dEf6hIj9lMn2pQr5tUv8xYz1BcDeFgHiJkLmNoPq";

    [Test]
    public void Wenn_der_rumpf_43_zeichen_hat_dann_ist_die_positivkontrolle_der_proben_gueltig()
    {
        Assert.That(Rumpf, Has.Length.EqualTo(43));
    }

    [TestCase("/api/kbe_{0}", "/api/kbe_…")]
    [TestCase("/api/%6Bbe_{0}", "/api/kbe_…")]
    [TestCase("/api/%256Bbe_{0}", "/api/kbe_…")]
    [TestCase("/api/%25256Bbe_{0}", "/api/kbe_…")]
    [TestCase("/api/kbe%5F{0}", "/api/kbe_…")]
    [TestCase("/api/KBE_{0}", "/api/kbe_…")]
    [TestCase("/api/%4BBE%5f{0}", "/api/kbe_…")]
    [TestCase("/api/kbe_{0}/boards", "/api/kbe_…")]
    [TestCase("/api/boards/kbe_{0}", "/api/boards/kbe_…")]
    [TestCase("/api/kb/e_{0}", "/api/kbe_…")]
    [TestCase("/api/kbe_{0}", "/api/kbe_…")]
    public void Wenn_der_key_in_irgendeiner_kodierung_im_pfad_steht_dann_traegt_das_ergebnis_keinen_teil_des_rumpfs(string vorlage, string erwartet)
    {
        var ergebnis = Schluesselmaske.Maskiere(string.Format(vorlage, Rumpf));

        Assert.That(ergebnis, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_der_key_auf_zwei_segmente_geteilt_ist_dann_ist_auch_das_folgesegment_weg()
    {
        var ergebnis = Schluesselmaske.Maskiere($"/api/kbe_{Rumpf[..20]}/{Rumpf[20..]}");

        Assert.That(ergebnis, Is.EqualTo("/api/kbe_…"));
    }

    [Test]
    public void Wenn_der_key_auf_42_zeichen_gekuerzt_ist_dann_traegt_das_ergebnis_kein_stueck_davon()
    {
        var ergebnis = Schluesselmaske.Maskiere($"/api/kbe_{Rumpf[..38]}");

        Assert.That(ergebnis, Is.EqualTo("/api/kbe_…"));
        Assert.That(ergebnis, Does.Not.Contain(Rumpf[..8]));
    }

    [TestCase("/api/boards/mein-board")]
    [TestCase("/api/boards/mein-board/aufgaben")]
    [TestCase("/api/boards/gr%C3%BCn")]
    [TestCase("/api/gibt-es-nicht")]
    [TestCase("/api/boards/100%")]
    [TestCase("/")]
    [TestCase("")]
    public void Wenn_der_pfad_keinen_key_traegt_dann_bleibt_er_unveraendert(string pfad)
    {
        Assert.That(Schluesselmaske.Maskiere(pfad), Is.EqualTo(pfad));
    }

    [Test]
    public void Wenn_der_pfad_null_ist_dann_ist_das_ergebnis_leer()
    {
        Assert.That(Schluesselmaske.Maskiere(null), Is.EqualTo(""));
    }
}
