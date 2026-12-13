using System.Text.Json;
using KanbanE.BL.Boards.Fever;

namespace KanbanE.BL.Tests.Boards.Fever;

// B1335 (R00131, Angriffsmatrix I0081 B1–B9): der Teilkörper — ein fehlendes Feld bleibt, null setzt zurück; leer, unbekannt, doppelt oder kein Objekt ist anfrage.ungueltig; ein bekanntes
// Feld mit falschem Wert nennt sein Fehlerwort, der erste in fester Reihenfolge; nie ein halber Stand.
[TestFixture]
public sealed class FevereingabeTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    private static Feveraenderung Aenderung(string text) =>
        ((Fevereingabe.Aenderung)Fevereingabe.Lies(Json(text))).Wert;

    [Test]
    public void Wenn_nur_das_Perzentil_genannt_ist_dann_bleibt_jedes_andere_Feld_ungenannt()
    {
        var aenderung = Aenderung("""{"perzentil":70}""");

        Assert.That(aenderung.Perzentil, Is.EqualTo(Feverangabe<int>.Setze(70)));
        Assert.That(new[] { aenderung.Puffer.Genannt, aenderung.Wochentage.Genannt, aenderung.Gelb.Genannt, aenderung.Rot.Genannt, aenderung.Aufloesung.Genannt, aenderung.Zieltermin.Genannt },
            Is.All.False, "ein fehlendes Feld ist nicht „zurücksetzen“");
    }

    [Test]
    public void Wenn_ein_Feld_null_ist_dann_heisst_es_zuruecksetzen_und_nur_dieses()
    {
        var aenderung = Aenderung("""{"perzentil":70,"puffer":null,"gelb":null,"zieltermin":null}""");

        Assert.That(aenderung.Puffer, Is.EqualTo(Feverangabe<int>.Zuruecksetzen));
        Assert.That(aenderung.Gelb, Is.EqualTo(Feverangabe<Feverzone>.Zuruecksetzen));
        Assert.That(aenderung.Zieltermin, Is.EqualTo(Feverangabe<DateOnly>.Zuruecksetzen));
        Assert.That(aenderung.Perzentil, Is.EqualTo(Feverangabe<int>.Setze(70)));
        Assert.That(new[] { aenderung.Wochentage.Genannt, aenderung.Rot.Genannt, aenderung.Aufloesung.Genannt }, Is.All.False);
    }

    [Test]
    public void Wenn_alle_sieben_Felder_genannt_sind_dann_tragen_sie_ihre_Werte()
    {
        var aenderung = Aenderung("""
            {"puffer":14,"perzentil":85,"wochentage":7,"gelb":{"von":10,"bis":60},"rot":{"von":20,"bis":90},"aufloesung":"woche","zieltermin":"2026-12-31"}
            """);

        Assert.That(aenderung, Is.EqualTo(new Feveraenderung(Feverangabe<int>.Setze(14), Feverangabe<int>.Setze(85), Feverangabe<int>.Setze(7), Feverangabe<Feverzone>.Setze(new Feverzone(10, 60)),
            Feverangabe<Feverzone>.Setze(new Feverzone(20, 90)), Feverangabe<int>.Setze(7), Feverangabe<DateOnly>.Setze(new DateOnly(2026, 12, 31)))));
    }

    [TestCase("""{}""", "leeres Objekt setzt nicht alles zurück")]
    [TestCase("""{"gelb":{"von":1,"bis":2},"gelb":null}""", "doppelter Schlüssel, ein Wert und null")]
    [TestCase("""{"puffer":5,"puffer":null}""", "doppelter Schlüssel, Wert vor null")]
    [TestCase("""{"puffer":null,"puffer":5}""", "doppelter Schlüssel, null vor Wert")]
    [TestCase("""{"puffer":5,"puffer":9}""", "doppelter Schlüssel, gleicher Name")]
    [TestCase("""{"puffer":5,"puffer":9}""", "doppelter Schlüssel, einer maskiert")]
    [TestCase("""{"gelb":{"von":1,"von":2,"bis":3}}""", "doppelter Schlüssel, verschachtelt")]
    [TestCase("""{"puffer":5,"foo":1}""", "unbekanntes Feld neben einem gültigen")]
    [TestCase("""{"Puffer":5}""", "Großschreibung")]
    [TestCase("""{"PUFFER":5}""", "Großschreibung")]
    [TestCase("""{"vorgabe":[]}""", "Feld der Antwort")]
    [TestCase("""{"boardId":7}""", "Massenzuweisung")]
    [TestCase("""{"zielspalte":1}""", "Feld einer anderen Einstellung")]
    [TestCase("""{"rechnenAb":"2026-11-01"}""", "Feld der Berichtsbasis")]
    [TestCase("""{"__proto__":1}""", "Prototyp")]
    [TestCase("""{"zieltermin ":"2026-12-31"}""", "Leerraum im Namen")]
    [TestCase("""[]""", "Liste")]
    [TestCase("""null""", "null")]
    [TestCase("\"x\"", "Text")]
    [TestCase("5", "Zahl")]
    [TestCase("""[{"op":"replace","path":"/puffer","value":5}]""", "JSON-Patch-Liste")]
    public void Wenn_die_Form_nicht_stimmt_dann_ist_es_anfrage_ungueltig(string koerper, string grund)
    {
        Assert.That(Fevereingabe.Lies(Json(koerper)), Is.EqualTo(new Fevereingabe.Abgewiesen("anfrage.ungueltig")), grund);
    }

    [TestCase("""{"puffer":0}""", "fever.puffer-ungueltig")]
    [TestCase("""{"puffer":"14"}""", "fever.puffer-ungueltig")]
    [TestCase("""{"puffer":1.0}""", "fever.puffer-ungueltig")]
    [TestCase("""{"puffer":true}""", "fever.puffer-ungueltig")]
    [TestCase("""{"perzentil":90}""", "fever.perzentil-ungueltig")]
    [TestCase("""{"wochentage":6}""", "fever.wochentage-ungueltig")]
    [TestCase("""{"gelb":{"von":1001,"bis":5}}""", "fever.zonen-ungueltig")]
    [TestCase("""{"rot":{"von":5}}""", "fever.zonen-ungueltig")]
    [TestCase("""{"gelb":{}}""", "fever.zonen-ungueltig")]
    [TestCase("""{"gelb":10}""", "fever.zonen-ungueltig")]
    [TestCase("""{"aufloesung":"Tag"}""", "fever.aufloesung-ungueltig")]
    [TestCase("""{"zieltermin":"2026-02-30"}""", "fever.zieltermin-ungueltig")]
    [TestCase("""{"zieltermin":""}""", "fever.zieltermin-ungueltig")]
    [TestCase("""{"zieltermin":20261231}""", "fever.zieltermin-ungueltig")]
    public void Wenn_ein_bekanntes_Feld_einen_falschen_Wert_traegt_dann_ist_es_das_Fehlerwort_des_Feldes(string koerper, string code)
    {
        Assert.That(Fevereingabe.Lies(Json(koerper)), Is.EqualTo(new Fevereingabe.Abgewiesen(code)));
    }

    [TestCase("""{"zieltermin":"x","puffer":99999,"perzentil":1,"wochentage":1,"gelb":null,"aufloesung":"x"}""", "fever.puffer-ungueltig")]
    [TestCase("""{"zieltermin":"x","perzentil":1,"wochentage":1,"gelb":{"von":-1,"bis":1},"aufloesung":"x"}""", "fever.perzentil-ungueltig")]
    [TestCase("""{"zieltermin":"x","wochentage":1,"gelb":{"von":-1,"bis":1},"aufloesung":"x"}""", "fever.wochentage-ungueltig")]
    [TestCase("""{"zieltermin":"x","rot":{"von":-1,"bis":1},"aufloesung":"x"}""", "fever.zonen-ungueltig")]
    [TestCase("""{"zieltermin":"x","aufloesung":"x"}""", "fever.aufloesung-ungueltig")]
    [TestCase("""{"puffer":14,"perzentil":70,"zieltermin":"x"}""", "fever.zieltermin-ungueltig")]
    public void Wenn_mehrere_Felder_ungueltig_sind_dann_gilt_der_erste_Fehler_in_der_Reihenfolge_Puffer_Perzentil_Woche_Zonen_Aufloesung_Zieltermin(string koerper, string code)
    {
        Assert.That(Fevereingabe.Lies(Json(koerper)), Is.EqualTo(new Fevereingabe.Abgewiesen(code)), "und nie eine Änderung mit den gültigen Feldern (alles oder nichts)");
    }
}
