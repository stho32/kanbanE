using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Boards.Strom;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Tests.Boards.Rechte;

[TestFixture]
public sealed class RechteordnungTests
{
    private static readonly DateTimeOffset Seit = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_Eintraege_geordnet_werden_dann_Administratoren_zuerst_dann_Name_ohne_Gross_Klein_dann_Kuerzel()
    {
        Rechteintrag[] eintraege =
        [
            Eintrag("tk", "Tom Kraus", Boardstufe.Bearbeiten),
            Eintrag("zz", "anna", Boardstufe.Eingeladen),
            Eintrag("mi", "Mira Imhof", Boardstufe.Administrator),
            Eintrag("aa", "Anna", Boardstufe.Eingeladen),
            Eintrag("ab", "Anna Berg", Boardstufe.Administrator)
        ];

        var geordnet = Rechteordnung.Ordne(eintraege);

        Assert.That(geordnet.Select(e => e.Kuerzel), Is.EqualTo(new[] { "ab", "mi", "aa", "zz", "tk" }));
    }

    [TestCase("recht.gewaehrt", true)]
    [TestCase("recht.geaendert", true)]
    [TestCase("recht.entzogen", true)]
    [TestCase("info.geaendert", false)]
    [TestCase("aufgabe.bewegt", false)]
    [TestCase("rechte", false)]
    public void Wenn_ein_Ereignis_die_Rechte_betrifft_dann_prueft_der_Strom_sofort(string art, bool erwartet)
    {
        var ereignis = new GeschriebenesEreignis(1, 1, art, Seit);

        Assert.That(BoardstromAbonnieren.VerlangtSichtbarkeitspruefung(ereignis), Is.EqualTo(erwartet));
    }

    private static Rechteintrag Eintrag(string kuerzel, string name, Boardstufe stufe) => new(1, kuerzel, name, stufe, Seit, false);
}
