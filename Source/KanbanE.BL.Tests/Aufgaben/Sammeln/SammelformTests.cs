using System.Diagnostics;
using System.Text;
using KanbanE.BL.Aufgaben.Sammeln;

namespace KanbanE.BL.Tests.Aufgaben.Sammeln;

// B1472 (Angriffsmatrix I0036 D7, D8, E1–E4, M3, M4): die Form aller Einträge kommt vor dem doppelten Eintrag, der kleinste fehlerhafte Index gewinnt, doppelt zählt über den Wert.
[TestFixture]
public sealed class SammelformTests
{
    private static readonly Guid Eins = Guid.Parse("3f2a9c1e-0000-4000-8000-000000000001");
    private static readonly Guid Zwei = Guid.Parse("3f2a9c1e-0000-4000-8000-000000000002");

    [Test]
    public void E1_Wenn_dieselbe_Aufgabe_zweimal_kommt_dann_ist_der_Index_des_zweiten_Vorkommens_gemeint()
    {
        var ergebnis = Pruefe($"[{{\"aufgabe\":\"{Eins}\"}},{{\"aufgabe\":\"{Zwei}\"}},{{\"aufgabe\":\"{Eins}\",\"titel\":\"x\"}}]");

        Assert.That(ergebnis, Is.EqualTo(new Sammelformergebnis.Doppelt(2)));
    }

    [Test]
    public void E2_Wenn_dieselbe_Aufgabe_gross_und_klein_geschrieben_kommt_dann_ist_sie_doppelt()
    {
        var ergebnis = Pruefe($"[{{\"aufgabe\":\"{Eins}\"}},{{\"aufgabe\":\"{Eins.ToString().ToUpperInvariant()}\"}}]");

        Assert.That(ergebnis, Is.EqualTo(new Sammelformergebnis.Doppelt(1)));
    }

    [TestCase("N{0:N}", "aufgabe.ungueltig")]
    [TestCase("{{{0}}}", "aufgabe.ungueltig")]
    [TestCase(" {0}", "aufgabe.ungueltig")]
    public void E2_Wenn_die_Schreibweise_der_Kennung_der_Einzelweg_nicht_annimmt_dann_ist_sie_ungueltig_und_nie_doppelt(string vorlage, string code)
    {
        var text = string.Format(vorlage, Eins);

        var ergebnis = Pruefe($"[{{\"aufgabe\":\"{Eins}\"}},{{\"aufgabe\":\"{text}\"}}]");

        Assert.That(ergebnis, Is.EqualTo(new Sammelformergebnis.EintragFalsch(1, code)));
    }

    [Test]
    public void E4_Wenn_Duplikat_und_Formfehler_zugleich_kommen_dann_gewinnt_der_Formfehler()
    {
        var ergebnis = Pruefe($"[{{\"aufgabe\":\"{Eins}\"}},{{\"aufgabe\":\"{Eins}\"}},{{\"aufgabe\":\"{Zwei}\",\"titel\":\"{new string('x', 201)}\"}}]");

        Assert.That(ergebnis, Is.EqualTo(new Sammelformergebnis.EintragFalsch(2, "titel.ungueltig")));
    }

    [Test]
    public void D7_Wenn_zwei_Eintraege_fehlerhaft_sind_dann_gewinnt_der_kleinste_Index()
    {
        var ergebnis = Pruefe($"[{{\"aufgabe\":\"{Eins}\"}},{{\"aufgabe\":\"{Zwei}\",\"titel\":\"\"}},{{\"aufgabe\":\"x\"}}]");

        Assert.That(ergebnis, Is.EqualTo(new Sammelformergebnis.EintragFalsch(1, "titel.ungueltig")));
    }

    [TestCase("[1]", 0, "anfrage.ungueltig")]
    [TestCase("[{}]", 0, "aufgabe.ungueltig")]
    [TestCase("[{\"aufgabe\":null}]", 0, "aufgabe.ungueltig")]
    [TestCase("[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"foo\":1}]", 0, "anfrage.ungueltig")]
    [TestCase("[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"titel\":\"a\",\"titel\":\"b\"}]", 0, "anfrage.ungueltig")]
    [TestCase("[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"version\":-1}]", 0, "version.ungueltig")]
    [TestCase("[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"faellig\":\"24.12.2026\"}]", 0, "faellig.ungueltig")]
    [TestCase("[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"labels\":\"ui\"}]", 0, "labels.ungueltig")]
    [TestCase("[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"klasse\":7}]", 0, "klasse.unbekannt")]
    public void D8_Wenn_ein_Eintrag_falsch_geformt_ist_dann_traegt_er_den_Code_des_Einzelwegs(string eintraege, int index, string code)
    {
        var ergebnis = Pruefe(eintraege);

        Assert.That(ergebnis, Is.EqualTo(new Sammelformergebnis.EintragFalsch(index, code)));
    }

    [Test]
    public void E3_Wenn_5000_Eintraege_dieselbe_Aufgabe_nennen_dann_bricht_die_Pruefung_am_ersten_zweiten_Vorkommen_ab_und_ist_linear()
    {
        var eintraege = "[" + string.Join(',', Enumerable.Repeat($"{{\"aufgabe\":\"{Eins}\"}}", 5000)) + "]";
        var uhr = Stopwatch.StartNew();

        var ergebnis = Pruefe(eintraege);

        Assert.That(ergebnis, Is.EqualTo(new Sammelformergebnis.Doppelt(1)));
        Assert.That(uhr.ElapsedMilliseconds, Is.LessThan(2000));
    }

    [Test]
    public void K4_Wenn_5000_verschiedene_Aufgaben_kommen_dann_sind_alle_geprueft_in_Anfragereihenfolge()
    {
        var kennungen = Enumerable.Range(0, 5000).Select(_ => Guid.NewGuid()).ToArray();
        var eintraege = "[" + string.Join(',', kennungen.Select(kennung => $"{{\"aufgabe\":\"{kennung}\",\"titel\":\"t\"}}")) + "]";

        var ergebnis = Pruefe(eintraege);

        var geprueft = (Sammelformergebnis.Geprueft)ergebnis;
        Assert.That(geprueft.Eintraege.Select(eintrag => eintrag.Aufgabe), Is.EqualTo(kennungen));
        Assert.That(geprueft.Eintraege.Select(eintrag => eintrag.Index), Is.EqualTo(Enumerable.Range(0, 5000)));
    }

    [TestCase("{\"aenderungen\":[],\"foo\":1}")]
    [TestCase("{\"aenderungen\":1}")]
    [TestCase("{\"zeitpunkt\":\"2026-12-24T10:00:00Z\",\"aenderungen\":[]}")]
    public void D6_Wenn_die_Wurzel_ein_zweites_Feld_oder_kein_Array_traegt_dann_ungueltig(string koerper)
    {
        var ergebnis = Sammelform.Pruefe(Encoding.UTF8.GetBytes(koerper));

        Assert.That(ergebnis, Is.TypeOf<Sammelformergebnis.WurzelUngueltig>());
    }

    private static Sammelformergebnis Pruefe(string eintraege) => Sammelform.Pruefe(Encoding.UTF8.GetBytes($"{{\"aenderungen\":{eintraege}}}"));
}
