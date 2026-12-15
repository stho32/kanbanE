using System.Text.Json;
using KanbanE.BL.Boards.Spalten;

namespace KanbanE.BL.Tests.Boards.Spalten;

// B1526 (R00149, Angriffsmatrix I0075 C5/C6 übertragen): der Teilkörper — ein fehlendes Feld bleibt, null setzt zurück; leer, unbekannt, doppelt oder kein Objekt ist anfrage.ungueltig;
// ein bekanntes Feld mit falschem Wert nennt sein Fehlerwort, der erste in fester Reihenfolge; nie ein halber Stand.
[TestFixture]
public sealed class SpalteneinstellungseingabeTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    private static Spalteneinstellungsaenderung Aenderung(string text) =>
        ((Spalteneinstellungseingabe.Aenderung)Spalteneinstellungseingabe.Lies(Json(text))).Wert;

    private static string Abweisung(string text) =>
        ((Spalteneinstellungseingabe.Abgewiesen)Spalteneinstellungseingabe.Lies(Json(text))).Fehlercode;

    [Test]
    public void Wenn_nur_die_Farbe_genannt_ist_dann_bleibt_jedes_andere_Feld_ungenannt_und_ist_nicht_zuruecksetzen()
    {
        var aenderung = Aenderung("""{"farbe":"teal"}""");

        Assert.That(aenderung.Farbe, Is.EqualTo(Spaltenangabe<string>.Setze("teal")));
        Assert.That(new[] { aenderung.WipGrenze.Genannt, aenderung.Notiz.Genannt, aenderung.Eigentuemer.Genannt, aenderung.Datumstrenner.Genannt }, Is.All.False,
            "ein fehlendes Feld ist nicht „zurücksetzen“ (Mutant: fehlt wie null)");
    }

    [Test]
    public void Wenn_ein_Feld_null_ist_dann_heisst_es_zuruecksetzen_und_nur_dieses()
    {
        var aenderung = Aenderung("""{"notiz":null,"wipGrenze":null,"farbe":null,"eigentuemer":null,"datumstrenner":true}""");

        Assert.That(aenderung.Notiz, Is.EqualTo(Spaltenangabe<string>.Zuruecksetzen));
        Assert.That(aenderung.WipGrenze, Is.EqualTo(Spaltenangabe<int>.Zuruecksetzen));
        Assert.That(aenderung.Farbe, Is.EqualTo(Spaltenangabe<string>.Zuruecksetzen));
        Assert.That(aenderung.Eigentuemer, Is.EqualTo(Spaltenangabe<string>.Zuruecksetzen));
        Assert.That(aenderung.Datumstrenner, Is.EqualTo(Spaltenangabe<bool>.Setze(true)));
    }

    [Test]
    public void Wenn_alle_fuenf_Felder_genannt_sind_dann_tragen_sie_ihre_Werte()
    {
        var aenderung = Aenderung("""{"wipGrenze":3,"notiz":"  nur Fertiges ","farbe":"green","eigentuemer":"human","datumstrenner":true}""");

        Assert.That(aenderung, Is.EqualTo(new Spalteneinstellungsaenderung(Spaltenangabe<int>.Setze(3), Spaltenangabe<string>.Setze("nur Fertiges"),
            Spaltenangabe<string>.Setze("green"), Spaltenangabe<string>.Setze("human"), Spaltenangabe<bool>.Setze(true))));
        Assert.That(aenderung.NenntEinFeld, Is.True);
    }

    [TestCase("""{}""", "leeres Objekt setzt nicht alles zurück")]
    [TestCase("""{"farbe":"red","farbe":"blue"}""", "doppelter Schlüssel, zwei Werte")]
    [TestCase("""{"notiz":"a","notiz":null}""", "doppelter Schlüssel, Wert vor null")]
    [TestCase("""{"notiz":null,"notiz":"a"}""", "doppelter Schlüssel, null vor Wert")]
    [TestCase("""{"wipGrenze":3,"wip":3}""", "unbekanntes Feld neben einem gültigen")]
    [TestCase("""{"wip":3}""", "unbekanntes Feld")]
    [TestCase("""{"Farbe":"red"}""", "Großschreibung")]
    [TestCase("""{"farbe ":"red"}""", "Leerraum im Namen")]
    [TestCase("""{"id":7}""", "Massenzuweisung der Spalte")]
    [TestCase("""{"boardId":7,"farbe":"red"}""", "Massenzuweisung des Boards")]
    [TestCase("""{"name":"X"}""", "Feld eines anderen Wegs")]
    [TestCase("""{"einstellungen":{"farbe":"red"}}""", "Feld der Antwort")]
    [TestCase("""{"__proto__":1}""", "Prototyp")]
    [TestCase("""[]""", "Liste")]
    [TestCase("""null""", "null")]
    [TestCase("\"x\"", "Text")]
    [TestCase("5", "Zahl")]
    [TestCase("""[{"op":"replace","path":"/farbe","value":"red"}]""", "JSON-Patch-Liste")]
    public void Wenn_die_Form_nicht_stimmt_dann_ist_es_anfrage_ungueltig(string koerper, string grund)
    {
        Assert.That(Spalteneinstellungseingabe.Lies(Json(koerper)), Is.EqualTo(new Spalteneinstellungseingabe.Abgewiesen("anfrage.ungueltig")), grund);
    }

    [Test]
    public void Wenn_der_Datumstrenner_null_ist_dann_ist_es_sein_Fehlerwort_denn_er_kennt_kein_zuruecksetzen()
    {
        Assert.That(Abweisung("""{"datumstrenner":null}"""), Is.EqualTo("spalte.datumstrenner-ungueltig"));
    }

    [TestCase("""{"datumstrenner":"true"}""")]
    [TestCase("""{"datumstrenner":1}""")]
    [TestCase("""{"datumstrenner":0}""")]
    [TestCase("""{"datumstrenner":[]}""")]
    public void Wenn_der_Datumstrenner_kein_Wahrheitswert_ist_dann_ist_es_sein_Fehlerwort(string koerper)
    {
        Assert.That(Abweisung(koerper), Is.EqualTo("spalte.datumstrenner-ungueltig"));
    }

    [Test]
    public void Wenn_mehrere_Felder_ungueltig_sind_dann_nennt_die_Abweisung_das_erste_in_der_Reihenfolge_der_Felder()
    {
        Assert.That(Abweisung("""{"datumstrenner":"x","eigentuemer":"x","farbe":"x","notiz":"","wipGrenze":0}"""), Is.EqualTo("spalte.wip-ungueltig"));
        Assert.That(Abweisung("""{"datumstrenner":"x","eigentuemer":"x","farbe":"x","notiz":""}"""), Is.EqualTo("spalte.notiz-leer"));
        Assert.That(Abweisung("""{"datumstrenner":"x","eigentuemer":"x","farbe":"x"}"""), Is.EqualTo("spalte.farbe-ungueltig"));
        Assert.That(Abweisung("""{"datumstrenner":"x","eigentuemer":"x"}"""), Is.EqualTo("spalte.eigentuemer-ungueltig"));
        Assert.That(Abweisung("""{"datumstrenner":"x"}"""), Is.EqualTo("spalte.datumstrenner-ungueltig"));
    }

    [Test]
    public void Wenn_ein_Feld_ungueltig_ist_dann_bleibt_kein_halber_Stand_uebrig()
    {
        var eingabe = Spalteneinstellungseingabe.Lies(Json("""{"farbe":"red","wipGrenze":0}"""));

        Assert.That(eingabe, Is.TypeOf<Spalteneinstellungseingabe.Abgewiesen>());
    }
}
