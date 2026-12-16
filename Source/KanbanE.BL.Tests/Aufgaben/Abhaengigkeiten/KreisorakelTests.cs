using KanbanE.BL.Aufgaben.Abhaengigkeiten;

namespace KanbanE.BL.Tests.Aufgaben.Abhaengigkeiten;

// B1785 (R00166 K4; Angriffsmatrix I0109 Z44, Z45): das Orakel ohne Datenbank. Der Kantenholer ist ein Fake, der jede geholte Aufgabe zählt.
[TestFixture]
public sealed class KreisorakelTests
{
    private const int Besuchte = Abhaengigkeitsgrenzen.HoechsteBesuchte;
    private const int Ebenen = Abhaengigkeitsgrenzen.HoechsteEbenen;

    [Test]
    public void Die_Deckel_sind_2000_besuchte_Aufgaben_und_100_Ebenen()
    {
        Assert.That(Abhaengigkeitsgrenzen.HoechsteBesuchte, Is.EqualTo(2000));
        Assert.That(Abhaengigkeitsgrenzen.HoechsteEbenen, Is.EqualTo(100));
    }

    [Test]
    public void Wenn_B_ueber_die_Kette_A_erreicht_dann_ist_es_ein_Kreis()
    {
        var kette = Graphmuster.Kette(2);

        var ergebnis = Kreisorakel.Suche(Holer(kette, out _), start: 0, ziel: 2, Besuchte, Ebenen);

        Assert.That(ergebnis, Is.EqualTo(new Kreisergebnis(Kreisbefund.Kreis, Besucht: 2, Ebenen: 2)));
    }

    [Test]
    public void Wenn_es_keinen_Weg_gibt_dann_ist_es_frei_und_die_Gegenrichtung_zaehlt_nicht()
    {
        var kette = Graphmuster.Kette(2);

        var frei = Kreisorakel.Suche(Holer(kette, out _), start: 2, ziel: 0, Besuchte, Ebenen);

        Assert.That(frei, Is.EqualTo(new Kreisergebnis(Kreisbefund.Frei, Besucht: 0, Ebenen: 0)), "von 2 aus gibt es keinen Vorgänger — 0 braucht 1 braucht 2 ist kein Weg von 2 nach 0");
    }

    [Test]
    public void Wenn_die_Raute_30_Stufen_hat_dann_holt_jede_Aufgabe_genau_einmal_und_das_Ergebnis_stimmt()
    {
        var raute = Graphmuster.Raute(30);
        var letzte = raute.Knoten - 1;

        var kreis = Kreisorakel.Suche(Holer(raute, out var geholt), start: 0, ziel: letzte, Besuchte, Ebenen);
        var frei = Kreisorakel.Suche(Holer(raute, out var geholtFrei), start: 0, ziel: raute.Knoten + 5, Besuchte, Ebenen);

        Assert.That(raute.Knoten, Is.EqualTo(61), "61 Aufgaben und 2^30 Pfade");
        Assert.That(kreis.Befund, Is.EqualTo(Kreisbefund.Kreis));
        Assert.That(frei, Is.EqualTo(new Kreisergebnis(Kreisbefund.Frei, Besucht: 60, Ebenen: 30)));
        Assert.That(geholt.Values, Is.All.EqualTo(1), "jede Aufgabe genau einmal geholt, nicht je Pfad");
        Assert.That(geholtFrei.Values, Is.All.EqualTo(1));
        Assert.That(geholtFrei, Has.Count.EqualTo(61), "Positivkontrolle: auch der letzte Knoten wurde nach Vorgängern gefragt");
    }

    [TestCase(2000, true, Kreisbefund.Kreis, TestName = "Genau 2000 besuchte Aufgaben, A unter ihnen: Kreis")]
    [TestCase(2001, true, Kreisbefund.Deckel, TestName = "2001 besuchte Aufgaben, A unter ihnen: Deckel — nie Kreis, nie frei")]
    [TestCase(2000, false, Kreisbefund.Frei, TestName = "Genau 2000 besuchte Aufgaben ohne A: frei")]
    [TestCase(2001, false, Kreisbefund.Deckel, TestName = "2001 besuchte Aufgaben ohne A: Deckel, nie frei")]
    public void Wenn_B_so_viele_Aufgaben_erreicht_dann_gilt_die_Spanne_des_Deckels(int erreichbare, bool mitZiel, Kreisbefund erwartet)
    {
        var baum = Graphmuster.Baum(erreichbare, breite: 20);
        var ziel = mitZiel ? erreichbare : baum.Knoten + 1;

        var ergebnis = Kreisorakel.Suche(Holer(baum, out _), start: 0, ziel, Besuchte, Ebenen);

        Assert.That(ergebnis.Befund, Is.EqualTo(erwartet));
        Assert.That(ergebnis.Besucht, Is.EqualTo(erreichbare), "die besuchte Zahl ist die der erreichten Aufgaben ohne B");
    }

    [TestCase(100, true, Kreisbefund.Kreis, TestName = "A auf Ebene 100: Kreis")]
    [TestCase(101, true, Kreisbefund.Deckel, TestName = "A auf Ebene 101: Deckel")]
    [TestCase(100, false, Kreisbefund.Frei, TestName = "Genau 100 Ebenen ohne A: frei")]
    [TestCase(101, false, Kreisbefund.Deckel, TestName = "101 Ebenen ohne A: Deckel, nie frei")]
    public void Wenn_die_Kette_so_viele_Ebenen_hat_dann_gilt_die_Spanne_der_Ebenen(int ebenen, bool mitZiel, Kreisbefund erwartet)
    {
        var kette = Graphmuster.Kette(ebenen);
        var ziel = mitZiel ? ebenen : kette.Knoten + 1;

        var ergebnis = Kreisorakel.Suche(Holer(kette, out _), start: 0, ziel, Besuchte, Ebenen);

        Assert.That(ergebnis.Befund, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_der_Deckel_klein_gesetzt_wird_dann_gilt_er_als_Parameter_und_nicht_als_feste_Zahl()
    {
        var baum = Graphmuster.Baum(30, breite: 5);

        var ergebnis = Kreisorakel.Suche(Holer(baum, out _), start: 0, ziel: 30, hoechsteBesuchte: 29, hoechsteEbenen: Ebenen);

        Assert.That(ergebnis.Befund, Is.EqualTo(Kreisbefund.Deckel));
    }

    private static Func<IReadOnlyList<int>, IReadOnlyList<int>> Holer(Graphmuster graph, out Dictionary<int, int> geholt)
    {
        var zaehler = new Dictionary<int, int>();
        geholt = zaehler;
        var vorgaenger = graph.Vorgaenger;
        return ebene =>
        {
            var kanten = new List<int>();
            foreach (var aufgabe in ebene)
            {
                zaehler[aufgabe] = zaehler.GetValueOrDefault(aufgabe) + 1;
                kanten.AddRange(vorgaenger[aufgabe]);
            }

            return kanten;
        };
    }
}
