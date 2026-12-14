using KanbanE.BL.Aufgaben.Commits;

namespace KanbanE.BL.Tests.Aufgaben.Commits;

// B1402 (R00138, Angriffsmatrix I0122 D1–D6): Auswahl der Neuen gegen Bestand und früher Angenommene, Obergrenze nach dem Überspringen.
[TestFixture]
public sealed class CommitauswahlTests
{
    private const int Kd = 1;
    private const int Gw = 2;

    private static Commitzeile Z(int anwendung, string hash) => new(anwendung, hash);

    private static IReadOnlyList<Commitzeile> Bestand(int anzahl) =>
        Enumerable.Range(0, anzahl).Select(nummer => Z(Kd, $"{nummer:x7}")).ToList();

    [Test]
    public void Wenn_Bestand_und_Aufruf_sich_decken_dann_sind_nur_die_Ungedeckten_neu_und_die_Gedeckten_uebersprungen()
    {
        var auswahl = Commitauswahl.Waehle([Z(Kd, "3f2a9c1")], [Z(Kd, "3f2a9c1d44e0"), Z(Gw, "3f2a9c1"), Z(Gw, "3f2a9c1d")]);

        Assert.That(auswahl.Neue, Is.EqualTo(new[] { Z(Gw, "3f2a9c1") }));
        Assert.That(auswahl.Uebersprungen, Is.EqualTo(2));
        Assert.That(auswahl.IstZuVoll, Is.False);
    }

    [Test]
    public void Wenn_zwei_Anwendungen_denselben_Hash_nennen_dann_bleiben_beide()
    {
        var auswahl = Commitauswahl.Waehle([], [Z(Kd, "3f2a9c1"), Z(Gw, "3f2a9c1")]);

        Assert.That(auswahl.Neue, Has.Count.EqualTo(2));
        Assert.That(Commitauswahl.Waehle([Z(Kd, "3f2a9c1")], [Z(Gw, "3f2a9c1")]).Neue, Has.Count.EqualTo(1));
    }

    [Test]
    public void Wenn_der_Aufruf_in_sich_ein_Praefixpaar_hat_dann_entscheidet_die_Aufnahmereihenfolge()
    {
        var langZuerst = Commitauswahl.Waehle([], [Z(Kd, "3f2a9c1d44e0"), Z(Kd, "3f2a9c1")]);
        var kurzZuerst = Commitauswahl.Waehle([], [Z(Kd, "3f2a9c1"), Z(Kd, "3f2a9c1d44e0")]);

        Assert.That(langZuerst.Neue, Is.EqualTo(new[] { Z(Kd, "3f2a9c1d44e0") }));
        Assert.That(kurzZuerst.Neue, Is.EqualTo(new[] { Z(Kd, "3f2a9c1") }));
    }

    [Test]
    public void Wenn_der_Bestand_den_langen_Hash_hat_dann_ersetzt_der_kurze_ihn_nicht()
    {
        var auswahl = Commitauswahl.Waehle([Z(Kd, "3f2a9c1d44e0")], [Z(Kd, "3f2a9c1")]);

        Assert.That(auswahl.Neue, Is.Empty);
        Assert.That(auswahl.Uebersprungen, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_zwei_Hashes_sich_nur_im_letzten_Zeichen_unterscheiden_dann_sind_beide_neu()
    {
        Assert.That(Commitauswahl.Waehle([], [Z(Kd, "3f2a9c1"), Z(Kd, "3f2a9c2")]).Neue, Has.Count.EqualTo(2));
    }

    [Test]
    public void Wenn_eine_Kette_im_Aufruf_steht_dann_deckt_der_dritte_den_ersten()
    {
        var auswahl = Commitauswahl.Waehle([], [Z(Kd, "aaaaaaa1"), Z(Kd, "aaaaaaa2"), Z(Kd, "aaaaaaa")]);

        Assert.That(auswahl.Neue.Select(zeile => zeile.Hash), Is.EqualTo(new[] { "aaaaaaa1", "aaaaaaa2" }));
        Assert.That(auswahl.Uebersprungen, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_am_Ende_hoechstens_500_Verweise_stehen_dann_ist_die_Aufgabe_nicht_zu_voll()
    {
        var neue = Enumerable.Range(0, 2).Select(nummer => Z(Kd, $"{nummer + 900:x7}")).ToList();

        Assert.That(Commitauswahl.Waehle(Bestand(499), neue).IstZuVoll, Is.True, "499 + 2");
        Assert.That(Commitauswahl.Waehle(Bestand(499), [neue[0]]).IstZuVoll, Is.False, "499 + 1");
        Assert.That(Commitauswahl.Waehle(Bestand(500), [neue[0]]).IstZuVoll, Is.True, "500 + 1");
        Assert.That(Commitauswahl.Waehle(Bestand(500), Bestand(500)).IstZuVoll, Is.False, "500 + nur Gedeckte");
        Assert.That(Commitauswahl.Waehle(Bestand(500), Bestand(500)).Neue, Is.Empty);
        Assert.That(Commitauswahl.Waehle(Bestand(498), [.. neue, .. Bestand(3)]).IstZuVoll, Is.False, "498 + 2 Neue + 3 Gedeckte");
        Assert.That(Commitauswahl.Waehle(Bestand(498), [.. neue, .. Bestand(3)]).Neue, Has.Count.EqualTo(2));
        Assert.That(Commitauswahl.Waehle([], Enumerable.Range(0, 500).Select(nummer => Z(Kd, $"{nummer:x7}")).ToList()).IstZuVoll, Is.False);
    }
}
