using System.Text;
using System.Text.Json;
using KanbanE.BL.Aufgaben.Fortschritt;

namespace KanbanE.BL.Tests.Aufgaben.Fortschritt;

[TestFixture]
public sealed class FortschrittspruefungTests
{
    [TestCase("""{"prozent":0}""", 0)]
    [TestCase("""{"prozent":100}""", 100)]
    [TestCase("""{"prozent":42,"kurzstatus":"　 "}""", 42)]
    public void Wenn_der_Prozentwert_ganz_und_im_Bereich_ist_dann_wird_er_auch_ohne_Text_gesetzt(string koerper, int erwartet)
    {
        var ergebnis = Fortschrittspruefung.Lies(Encoding.UTF8.GetBytes(koerper));
        Assert.That(ergebnis.Fehler, Is.Null);
        Assert.That(ergebnis.Anfrage?.Prozent, Is.EqualTo(erwartet));
        Assert.That(ergebnis.Anfrage?.Kurzstatus, Is.Null);
    }

    [TestCase("""{"prozent":null}""", "fortschritt.leer")]
    [TestCase("""{"kurzstatus":"   "}""", "fortschritt.leer")]
    [TestCase("""{"kurzstatus":"\t"}""", "fortschritt.kurzstatus-ungueltig")]
    [TestCase("""{"kurzstatus":"\u202e"}""", "fortschritt.kurzstatus-ungueltig")]
    [TestCase("""{"kurzstatus":"\u200d"}""", "fortschritt.kurzstatus-ungueltig")]
    [TestCase("""{"prozent":101}""", "fortschritt.prozent-ungueltig")]
    [TestCase("""{"prozent":-1}""", "fortschritt.prozent-ungueltig")]
    [TestCase("""{"prozent":75.5}""", "fortschritt.prozent-ungueltig")]
    [TestCase("""{"prozent":"75"}""", "fortschritt.prozent-ungueltig")]
    [TestCase("""{"prozent":true}""", "fortschritt.prozent-ungueltig")]
    [TestCase("""{"prozent":1,"prozent":2}""", "anfrage.ungueltig")]
    [TestCase("""{"prozent":1,"farbe":2}""", "anfrage.ungueltig")]
    public void Wenn_die_Anfrage_keinen_gueltigen_Stand_beschreibt_dann_nennt_die_Antwort_den_Grund(string koerper, string fehler)
    {
        var ergebnis = Fortschrittspruefung.Lies(Encoding.UTF8.GetBytes(koerper));
        Assert.That(ergebnis, Is.EqualTo(new Fortschrittspruefung.Lesung(null, fehler)));
    }

    [TestCase("a", "a")]
    [TestCase("e\u0301", "\u00e9")]
    [TestCase("\U0001D11E", "\U0001D11E")]
    public void Wenn_der_Normalform_genau_120_Codepunkte_bleiben_dann_passen_sie_und_einer_mehr_nicht(string roh, string nfc)
    {
        var grenze = string.Concat(Enumerable.Repeat(roh, 120));
        var gueltig = Fortschrittspruefung.Lies(JsonSerializer.SerializeToUtf8Bytes(new { kurzstatus = " " + grenze + " " }));
        var ungueltig = Fortschrittspruefung.Lies(JsonSerializer.SerializeToUtf8Bytes(new { kurzstatus = grenze + roh }));

        Assert.That(gueltig.Fehler, Is.Null);
        Assert.That(gueltig.Anfrage?.Kurzstatus, Is.EqualTo(string.Concat(Enumerable.Repeat(nfc, 120))));
        Assert.That(ungueltig, Is.EqualTo(new Fortschrittspruefung.Lesung(null, "fortschritt.kurzstatus-ungueltig")));
    }
}
