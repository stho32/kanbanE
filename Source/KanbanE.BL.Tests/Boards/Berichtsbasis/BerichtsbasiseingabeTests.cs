using System.Text.Json;
using KanbanE.BL.Boards.Berichtsbasis;

namespace KanbanE.BL.Tests.Boards.Berichtsbasis;

// B1321 (R00130, Angriffsmatrix I0080 C3–C6, E5, E6): was der Körper tragen darf — genau ein Feld, kein doppeltes, der richtige JSON-Typ; nur null setzt zurück.
[TestFixture]
public sealed class BerichtsbasiseingabeTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    [Test]
    public void Wenn_der_Koerper_ein_Datum_traegt_dann_ist_die_Eingabe_dieser_Tag()
    {
        Assert.That(Berichtsbasiseingabe.LiesDatum(Json("""{"datum":"2026-11-01"}""")), Is.EqualTo(new Berichtsbasiseingabe.Datum(new DateOnly(2026, 11, 1))));
    }

    [Test]
    public void Wenn_der_Koerper_null_traegt_dann_ist_die_Eingabe_das_Zuruecksetzen()
    {
        Assert.That(Berichtsbasiseingabe.LiesDatum(Json("""{"datum":null}""")), Is.EqualTo(new Berichtsbasiseingabe.Datum(null)));
        Assert.That(Berichtsbasiseingabe.LiesSpalte(Json("""{"spalteId":null}""")), Is.EqualTo(new Berichtsbasiseingabe.Spalte(null)));
    }

    [TestCase("""{"datum":""}""", "leerer Text setzt nicht zurück")]
    [TestCase("""{"datum":"2026-1-1"}""", "kein Tag")]
    [TestCase("""{"datum":"2101-01-01"}""", "außerhalb des Bereichs")]
    public void Wenn_das_Datum_ein_Text_mit_unzulaessigem_Wert_ist_dann_ist_es_berichtsbasis_datum_ungueltig(string koerper, string grund)
    {
        Assert.That(Berichtsbasiseingabe.LiesDatum(Json(koerper)), Is.EqualTo(new Berichtsbasiseingabe.Abgewiesen("berichtsbasis.datum-ungueltig")), grund);
    }

    [TestCase("""{}""", "fehlendes Feld")]
    [TestCase("""{"datum":"2026-11-01","datum":"2026-12-01"}""", "doppelter Schlüssel (letzter gewinnt wäre ein Schlupfloch)")]
    [TestCase("""{"datum":"2026-11-01","extra":1}""", "zweites Feld")]
    [TestCase("""{"datum":"2026-11-01","spalteId":3}""", "Feld des anderen Wegs")]
    [TestCase("""{"spalteId":3}""", "nur das Feld des anderen Wegs")]
    [TestCase("""{"Datum":"2026-11-01"}""", "Groß-/Kleinschreibung")]
    [TestCase("""{"datum":20261101}""", "Zahl statt Text")]
    [TestCase("""{"datum":true}""", "Wahrheitswert")]
    [TestCase("""{"datum":["2026-11-01"]}""", "Liste")]
    [TestCase("""{"datum":{"tag":"2026-11-01"}}""", "Objekt")]
    [TestCase("""["2026-11-01"]""", "Körper ist eine Liste")]
    [TestCase("\"2026-11-01\"", "Körper ist ein Text")]
    [TestCase("null", "Körper ist null")]
    public void Wenn_die_Form_nicht_stimmt_dann_ist_es_anfrage_ungueltig(string koerper, string grund)
    {
        Assert.That(Berichtsbasiseingabe.LiesDatum(Json(koerper)), Is.EqualTo(new Berichtsbasiseingabe.Abgewiesen("anfrage.ungueltig")), grund);
    }

    [TestCase("""{"spalteId":1}""", 1)]
    [TestCase("""{"spalteId":7}""", 7)]
    [TestCase("""{"spalteId":2147483647}""", 2147483647)]
    public void Wenn_die_Spalte_eine_ganze_Zahl_im_Bereich_ist_dann_ist_die_Eingabe_diese_Id(string koerper, int id)
    {
        Assert.That(Berichtsbasiseingabe.LiesSpalte(Json(koerper)), Is.EqualTo(new Berichtsbasiseingabe.Spalte(id)));
    }

    [TestCase("""{"spalteId":0}""")]
    [TestCase("""{"spalteId":-1}""")]
    [TestCase("""{"spalteId":-0}""")]
    [TestCase("""{"spalteId":1.0}""")]
    [TestCase("""{"spalteId":7.5}""")]
    [TestCase("""{"spalteId":1e0}""")]
    [TestCase("""{"spalteId":2147483648}""")]
    [TestCase("""{"spalteId":99999999999999999999}""")]
    [TestCase("""{"spalteId":"7"}""")]
    [TestCase("""{"spalteId":""}""")]
    [TestCase("""{"spalteId":true}""")]
    [TestCase("""{"spalteId":false}""")]
    [TestCase("""{"spalteId":[7]}""")]
    [TestCase("""{"spalteId":{"id":7}}""")]
    public void Wenn_die_Spalte_keine_ganze_Zahl_von_1_bis_2147483647_ist_dann_ist_es_berichtsbasis_spalte_ungueltig(string koerper)
    {
        Assert.That(Berichtsbasiseingabe.LiesSpalte(Json(koerper)), Is.EqualTo(new Berichtsbasiseingabe.Abgewiesen("berichtsbasis.spalte-ungueltig")));
    }

    [TestCase("""{}""")]
    [TestCase("""{"spalteId":3,"spalteId":4}""")]
    [TestCase("""{"spalteId":3,"extra":1}""")]
    [TestCase("""{"datum":"2026-11-01"}""")]
    [TestCase("""[3]""")]
    [TestCase("""3""")]
    public void Wenn_die_Form_des_Spaltenkoerpers_nicht_stimmt_dann_ist_es_anfrage_ungueltig(string koerper)
    {
        Assert.That(Berichtsbasiseingabe.LiesSpalte(Json(koerper)), Is.EqualTo(new Berichtsbasiseingabe.Abgewiesen("anfrage.ungueltig")));
    }
}
