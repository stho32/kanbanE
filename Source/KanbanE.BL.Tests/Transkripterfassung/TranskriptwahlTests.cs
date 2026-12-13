using System.Text.Json;
using KanbanE.BL.Transkripterfassung;

namespace KanbanE.BL.Tests.Transkripterfassung;

// B1346 (R00135, Angriffsmatrix I0082 B1–B6): nur ein JSON-Boolean im einzigen Feld „erfassen“ wählt; jede andere Form ist `WertUngueltig` und setzt nie zurück
// (null, {} und leer sind kein „Vorgabe“). Das Ereigniswort je Board-Wert steht an einer Stelle.
[TestFixture]
public sealed class TranskriptwahlTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    [TestCase("""{"erfassen":true}""", true)]
    [TestCase("""{"erfassen":false}""", false)]
    [TestCase("""  { "erfassen" :  true }  """, true)]
    public void Wenn_der_Koerper_genau_ein_Boolean_im_Feld_erfassen_traegt_dann_gilt_er(string text, bool erwartet)
    {
        var wahl = Transkriptwahl.Lies(Json(text));

        Assert.That(wahl, Is.EqualTo(new Transkriptwahl.An(erwartet)));
    }

    [TestCase("""{"erfassen":"true"}""", "Text statt Boolean")]
    [TestCase("""{"erfassen":"false"}""", "Text statt Boolean")]
    [TestCase("""{"erfassen":"vorgabe"}""", "das Wort der Vorgabe setzt nicht zurück")]
    [TestCase("""{"erfassen":"an"}""", "das Wort der Anzeige")]
    [TestCase("""{"erfassen":1}""", "Zahl 1")]
    [TestCase("""{"erfassen":0}""", "Zahl 0")]
    [TestCase("""{"erfassen":1.0}""", "Zahl 1.0")]
    [TestCase("""{"erfassen":null}""", "null setzt nie zurück")]
    [TestCase("""{"erfassen":[true]}""", "Liste")]
    [TestCase("""{"erfassen":{"erfassen":true}}""", "Objekt")]
    [TestCase("""{}""", "leeres Objekt setzt nicht zurück")]
    [TestCase("""{"erfassen":true,"x":1}""", "zweites Feld")]
    [TestCase("""{"erfassen":true,"vorgabe":false}""", "die Vorgabe ist kein Eingabefeld")]
    [TestCase("""{"erfassen":true,"quelle":"vorgabe"}""", "die Quelle ist kein Eingabefeld")]
    [TestCase("""{"Erfassen":true}""", "Groß-/Kleinschreibung ordinal")]
    [TestCase("""{"erfassen ":true}""", "Leerzeichen im Namen")]
    [TestCase("""{"wert":true}""", "anderes Feld")]
    [TestCase("""{"erfassen":true,"erfassen":false}""", "doppelter Schlüssel, erst true")]
    [TestCase("""{"erfassen":false,"erfassen":true}""", "doppelter Schlüssel, erst false")]
    [TestCase("""{"erfassen":true,"erfassen":true}""", "doppelter Schlüssel, gleicher Wert")]
    [TestCase("""{"erfassen":null,"erfassen":true}""", "doppelter Schlüssel mit null")]
    [TestCase("""[true]""", "Liste statt Objekt")]
    [TestCase("""true""", "Boolean statt Objekt")]
    [TestCase("""null""", "null statt Objekt")]
    [TestCase("""5""", "Zahl statt Objekt")]
    [TestCase("\"x\"", "Text statt Objekt")]
    public void Wenn_der_Koerper_eine_andere_Form_hat_dann_ist_der_Wert_ungueltig_und_nie_eine_Wahl(string text, string grund)
    {
        var wahl = Transkriptwahl.Lies(Json(text));

        Assert.That(wahl, Is.TypeOf<Transkriptwahl.WertUngueltig>(), grund);
    }

    [TestCase(true, "an")]
    [TestCase(false, "aus")]
    [TestCase(null, "vorgabe")]
    public void Das_Ereigniswort_je_Board_Wert_steht_an_einer_Stelle(bool? boardwert, string erwartet)
    {
        Assert.That(Transkriptwahl.Wort(boardwert), Is.EqualTo(erwartet));
    }
}
