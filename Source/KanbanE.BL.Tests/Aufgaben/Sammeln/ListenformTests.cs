using System.Text.Json;
using KanbanE.BL.Aufgaben.Sammeln;

namespace KanbanE.BL.Tests.Aufgaben.Sammeln;

// R00171 (Angriffsmatrix I0096 D1–D3, E1, K1): die strenge Leseform der Liste — die Wurzel hängt nur vom eigenen Körper ab, die Zeilen werden nach ihrer Form beurteilt,
// der kleinste fehlerhafte Index gewinnt.
[TestFixture]
public sealed class ListenformTests
{
    [TestCase("""{"board":"e","aufgaben":[]}""")]
    [TestCase("""{"board":"e","spalte":3,"zustaendige":["mi"],"aufgaben":["A"]}""")]
    [TestCase("""{"board":null,"aufgaben":[]}""")]
    [TestCase("""{"aufgaben":[]}""")]
    public void D1_Wenn_die_Wurzel_nur_bekannte_Felder_je_einmal_traegt_dann_wird_sie_gelesen(string json)
    {
        Assert.That(Listenform.LiesWurzel(Lies(json)), Is.Not.Null);
    }

    [TestCase("""{"board":"e","aufgaben":[],"zeitpunkt":"x"}""")]
    [TestCase("""{"board":"e","aufgaben":[],"key":"k"}""")]
    [TestCase("""{"board":"e","aufgaben":[],"schnelleingabe":true}""")]
    [TestCase("""{"board":"e","aufgaben":[],"beschreibung":"x"}""")]
    [TestCase("""{"board":"e","aufgaben":[],"__proto__":{}}""")]
    [TestCase("""{"Board":"e","aufgaben":[]}""")]
    [TestCase("""{"board":"e","Aufgaben":[]}""")]
    [TestCase("""{"board":"e","board":"f","aufgaben":[]}""")]
    [TestCase("""{"board":["e"],"aufgaben":[]}""")]
    [TestCase("""{"board":1,"aufgaben":[]}""")]
    [TestCase("""{"board":"e","aufgaben":"A"}""")]
    [TestCase("""{"board":"e","aufgaben":{}}""")]
    [TestCase("""{"board":"e"}""")]
    public void D1_Wenn_die_Wurzel_etwas_Unbekanntes_Doppeltes_oder_Falsches_traegt_dann_ist_sie_ungueltig(string json)
    {
        Assert.That(Listenform.LiesWurzel(Lies(json)), Is.Null);
    }

    [TestCase("""{"board":"e","aufgaben":[],"spalte":"2"}""", "spalte.ungueltig")]
    [TestCase("""{"board":"e","aufgaben":[],"spalte":2.5}""", "spalte.ungueltig")]
    [TestCase("""{"board":"e","aufgaben":[],"spalte":[1]}""", "spalte.ungueltig")]
    [TestCase("""{"board":"e","aufgaben":[],"zustaendige":"mi"}""", "zustaendige.ungueltig")]
    [TestCase("""{"board":"e","aufgaben":[],"zustaendige":[1]}""", "zustaendige.ungueltig")]
    public void D6_Wenn_der_Kopf_falsch_ist_dann_nennt_er_den_Code_des_Kopfes(string json, string erwartet)
    {
        var (kopf, fehler) = Listenform.LiesKopf(Listenform.LiesWurzel(Lies(json))!);

        Assert.That((kopf, fehler), Is.EqualTo(((Listenvorspann?)null, erwartet)));
    }

    [Test]
    public void D6_Wenn_Spalte_und_Zustaendige_fehlen_oder_null_sind_dann_gilt_der_Standard()
    {
        var (kopf, fehler) = Listenform.LiesKopf(Listenform.LiesWurzel(Lies("""{"board":"e","spalte":null,"zustaendige":null,"aufgaben":[]}"""))!);

        Assert.That(fehler, Is.Null);
        Assert.That(kopf!.Spalte, Is.Null);
        Assert.That(kopf.Zustaendige, Is.Null);
    }

    [TestCase("""["A","B",42,"D",{}]""", 2, "anfrage.ungueltig")]
    [TestCase("""["A",null]""", 1, "anfrage.ungueltig")]
    [TestCase("""["A",[]]""", 1, "anfrage.ungueltig")]
    [TestCase("""["A","  "]""", 1, "titel.ungueltig")]
    [TestCase("""[{}]""", 0, "titel.ungueltig")]
    [TestCase("""[{"titel":1}]""", 0, "titel.ungueltig")]
    [TestCase("""[{"titel":"A","titel":"B"}]""", 0, "anfrage.ungueltig")]
    [TestCase("""[{"titel":"A","board":"p"}]""", 0, "anfrage.ungueltig")]
    [TestCase("""[{"titel":"A","key":"k"}]""", 0, "anfrage.ungueltig")]
    [TestCase("""[{"titel":"A","zeitpunkt":"x"}]""", 0, "anfrage.ungueltig")]
    [TestCase("""[{"Titel":"A"}]""", 0, "anfrage.ungueltig")]
    [TestCase("""[{"titel":"A","zustaendige":"mi"}]""", 0, "zustaendige.ungueltig")]
    [TestCase("""[{"titel":"A","labels":"x"}]""", 0, "labels.ungueltig")]
    [TestCase("""[{"titel":"A","klasse":1}]""", 0, "klasse.unbekannt")]
    [TestCase("""[{"titel":"A","faellig":"2026-02-30"}]""", 0, "faellig.ungueltig")]
    public void D3_Wenn_eine_Zeile_falsch_ist_dann_gewinnt_der_kleinste_Index_mit_dem_Code_der_Form(string zeilen, int index, string code)
    {
        var ergebnis = Listenform.LiesZeilen(Lies(zeilen));

        Assert.That(ergebnis, Is.EqualTo(new Zeilenergebnis.Falsch(index, code)));
    }

    [Test]
    public void K1_Wenn_Text_und_Objekt_gemischt_kommen_dann_entstehen_Zeilen_in_Zeilenfolge_mit_Index()
    {
        var ergebnis = Listenform.LiesZeilen(Lies("""["A",{"titel":"B","zustaendige":["mi"],"labels":["ui"],"faellig":"2026-12-24"},{"titel":"C","zustaendige":[]}]"""));

        Assert.That(ergebnis, Is.TypeOf<Zeilenergebnis.Geprueft>());
        var zeilen = ((Zeilenergebnis.Geprueft)ergebnis).Zeilen;
        Assert.That(zeilen.Select(zeile => (zeile.Index, zeile.Titel)), Is.EqualTo(new[] { (0, "A"), (1, "B"), (2, "C") }));
        Assert.That(zeilen[0].Zustaendige, Is.Null, "ohne eigene Angabe gilt die des Kopfes");
        Assert.That(zeilen[2].Zustaendige, Is.Not.Null, "eine leere eigene Liste ersetzt die des Kopfes als Ganzes");
    }

    private static JsonElement Lies(string json) => JsonDocument.Parse(json).RootElement;
}
