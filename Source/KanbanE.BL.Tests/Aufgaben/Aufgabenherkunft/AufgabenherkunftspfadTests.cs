using KanbanE.BL.Aufgaben.Aufgabenherkunft;

namespace KanbanE.BL.Tests.Aufgaben.Aufgabenherkunft;

// B0540 (Angriffsmatrix I0108 E2, P1–P9): Kennung und Element aus derselben Zerlegung des rohen Request-Targets, genau einmal streng dekodiert.
[TestFixture]
public sealed class AufgabenherkunftspfadTests
{
    private const string Kennung = "6f9619ff-8b86-d011-b42d-00c04fc964ff";
    private const string Anfang = "/api/aufgaben/" + Kennung + "/herkunft/";

    [TestCase("kd:I0007", "kd:I0007")]
    [TestCase("kd%3AI0007", "kd:I0007")]
    [TestCase("kd%3aI0007", "kd:I0007")]
    [TestCase("kd:%2541", "kd:%41")]
    [TestCase("kd:%252F", "kd:%2F")]
    [TestCase("kd:%25252F", "kd:%252F")]
    [TestCase("kd:a%2Fb", "kd:a/b")]
    [TestCase("kd:%2F", "kd:/")]
    [TestCase("kd:%25", "kd:%")]
    [TestCase("kd:%2525", "kd:%25")]
    [TestCase("kd:50%25", "kd:50%")]
    [TestCase("kd:a%3Fb", "kd:a?b")]
    [TestCase("kd:a%23b", "kd:a#b")]
    [TestCase("kd:a+b", "kd:a+b")]
    [TestCase("kd:a%2Bb", "kd:a+b")]
    [TestCase("kd:a%20b", "kd:a b")]
    [TestCase("kd:a:b", "kd:a:b")]
    [TestCase("kd%3Aa%3Ab", "kd:a:b")]
    [TestCase("kd:%F0%9F%98%80", "kd:😀")]
    [TestCase("kd:%EF%BF%BE", "kd:￾")]
    [TestCase("kd:..", "kd:..")]
    public void Wenn_das_Element_kodiert_ist_dann_wird_es_genau_einmal_dekodiert(string roh, string element)
    {
        var pfad = Aufgabenherkunftspfad.Zerlege(Anfang + roh);

        Assert.That(pfad, Is.EqualTo(new Herkunftspfad.Weg(Kennung, element)));
    }

    [TestCase("kd:%FF")]
    [TestCase("kd:%C0%AF")]
    [TestCase("kd:%E0%80%AE")]
    [TestCase("kd:%ED%A0%BD")]
    [TestCase("kd:%ED%B8%80")]
    [TestCase("kd:%F0%9F%98")]
    [TestCase("kd:%F4%90%80%80")]
    [TestCase("kd:%")]
    [TestCase("kd:%4")]
    [TestCase("kd:%G1")]
    [TestCase("kd:%u0041")]
    [TestCase("kd:ä")]
    [TestCase("kd:a b")]
    [TestCase("kd:a\u007Fb")]
    public void Wenn_das_Element_nicht_streng_dekodierbar_ist_dann_ist_es_ungueltig_und_nie_Text(string roh)
    {
        var pfad = Aufgabenherkunftspfad.Zerlege(Anfang + roh);

        Assert.That(pfad, Is.EqualTo(new Herkunftspfad.Weg(Kennung, null)));
    }

    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/kd:a/b")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/kd:x/..")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/kd:x/../kd:y")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/./kd:x")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/../herkunft/kd:x")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/kd:x/")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft//kd:x")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/%2e%2e")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/.")]
    [TestCase("/api/aufgaben/AAAA/../" + Kennung + "/herkunft/kd:x")]
    [TestCase("/api/aufgaben/" + Kennung + "/../" + Kennung + "/herkunft/kd:x")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunft/../../" + Kennung + "/herkunft/kd:x")]
    [TestCase("/api/aufgaben/%2e%2e/herkunft/kd:x")]
    [TestCase("/api/aufgaben/../herkunft/kd:x")]
    [TestCase("//api/aufgaben/" + Kennung + "/herkunft/kd:x")]
    [TestCase("/api/aufgaben/" + Kennung + "/herkunftx/kd:x")]
    public void Wenn_der_Rohpfad_Punktsegmente_oder_eine_andere_Form_hat_dann_ist_es_kein_Weg(string rohziel)
    {
        Assert.That(Aufgabenherkunftspfad.Zerlege(rohziel), Is.EqualTo(new Herkunftspfad.KeinWeg()));
    }

    [Test]
    public void Wenn_eine_Abfrage_folgt_oder_die_festen_Teile_gross_geschrieben_sind_dann_zaehlt_nur_der_Pfad()
    {
        Assert.That(Aufgabenherkunftspfad.Zerlege(Anfang + "kd:a?b=1"), Is.EqualTo(new Herkunftspfad.Weg(Kennung, "kd:a")));
        Assert.That(Aufgabenherkunftspfad.Zerlege("/API/AUFGABEN/" + Kennung.ToUpperInvariant() + "/HERKUNFT/kd:I0007"),
            Is.EqualTo(new Herkunftspfad.Weg(Kennung.ToUpperInvariant(), "kd:I0007")));
    }

    [Test]
    public void Wenn_das_Element_ueber_1211_Rohzeichen_hat_dann_bricht_die_Pruefung_ab()
    {
        var grenze = "kd:" + new string('a', Aufgabenherkunftspfad.HoechstensRohzeichen - 3);

        Assert.That(Aufgabenherkunftspfad.Dekodiere(grenze), Is.EqualTo(grenze));
        Assert.That(Aufgabenherkunftspfad.Dekodiere(grenze + "a"), Is.Null);
        var laengsteGueltige = "abcdefgh%3A" + string.Concat(Enumerable.Repeat("%F0%9F%98%80", 100));
        Assert.That(Aufgabenherkunftspfad.Dekodiere(laengsteGueltige), Is.EqualTo("abcdefgh:" + string.Concat(Enumerable.Repeat("😀", 100))));
    }
}
