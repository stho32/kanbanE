using System.Data.SqlTypes;
using KanbanE.BL.Aufgaben.Sammeln;

namespace KanbanE.BL.Tests.Aufgaben.Sammeln;

// B1470 (Angriffsmatrix I0036 H3, M11): die Sperrfolge ist die Ordnung des Servers, nie die des Programms, und die Scheiben sind höchstens 1000 groß.
[TestFixture]
public sealed class SammelreihenfolgeTests
{
    [Test]
    public void H3_Wenn_die_Ordnung_des_Programms_von_der_des_Servers_abweicht_dann_sortiert_die_Reihenfolge_nach_dem_Server()
    {
        var kennungen = Enumerable.Range(0, 200).Select(_ => Guid.NewGuid()).ToArray();
        Assert.That(kennungen.Order().ToArray(), Is.Not.EqualTo(kennungen.OrderBy(kennung => new SqlGuid(kennung)).ToArray()), "Voraussetzung: die Ordnungen weichen ab");

        var scheiben = Sammelreihenfolge.Aufsteigend(kennungen);

        Assert.That(scheiben.SelectMany(scheibe => scheibe), Is.EqualTo(kennungen.OrderBy(kennung => new SqlGuid(kennung))));
    }

    [TestCase(1, 1)]
    [TestCase(1000, 1)]
    [TestCase(1001, 2)]
    [TestCase(2000, 2)]
    [TestCase(5000, 5)]
    public void H1_Wenn_n_Aufgaben_gesperrt_werden_dann_haelt_keine_Scheibe_mehr_als_1000(int anzahl, int scheiben)
    {
        var kennungen = Enumerable.Range(0, anzahl).Select(_ => Guid.NewGuid()).ToArray();

        var ergebnis = Sammelreihenfolge.Aufsteigend(kennungen);

        Assert.That(ergebnis, Has.Count.EqualTo(scheiben));
        Assert.That(ergebnis.All(scheibe => scheibe.Length <= 1000), Is.True);
        Assert.That(ergebnis.Sum(scheibe => scheibe.Length), Is.EqualTo(anzahl));
    }

    [Test]
    public void H3_Wenn_zwei_Aufrufe_dieselbe_Menge_in_gegenlaeufiger_Reihenfolge_senden_dann_ist_die_Sperrfolge_gleich()
    {
        var kennungen = Enumerable.Range(0, 3000).Select(_ => Guid.NewGuid()).ToArray();

        var vorwaerts = Sammelreihenfolge.Aufsteigend(kennungen).SelectMany(scheibe => scheibe);
        var rueckwaerts = Sammelreihenfolge.Aufsteigend(kennungen.Reverse().ToArray()).SelectMany(scheibe => scheibe);

        Assert.That(rueckwaerts, Is.EqualTo(vorwaerts));
    }
}
