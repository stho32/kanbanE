using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Kuerzelwechsel;

namespace KanbanE.BL.IntegrationTests.Personen.Kuerzelwechsel;

// B0616 (R00052 K2, Angriffsmatrix I0199 Z1, Z3, Z5): Zählung gegen SQL Server in der Kollation des Projekts.
[TestFixture]
public sealed class KuerzelfolgenZaehlenTests
{
    [Test]
    public async Task Wenn_das_Rechenbeispiel_gezaehlt_wird_dann_zwei_Zustaendigkeiten_zwei_Aufgaben_ein_Info_Bereich_und_fremde_Boards_zaehlen_mit()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await welt.GegebenDasRechenbeispielAsync();

        var folgen = await ZaehleAsync(welt, "pk");
        await welt.LegeAufgabeAnAsync(welt.Geheim, "Geheim @pk", "pk");
        var mitGeheim = await ZaehleAsync(welt, "pk");

        Assert.That(folgen, Is.EqualTo(new Kuerzelfolgen(2, 2, 1, Personenart.Agent, false)));
        Assert.That(mitGeheim, Is.EqualTo(new Kuerzelfolgen(3, 3, 1, Personenart.Agent, false)), "der Superadmin sieht alle Boards");
    }

    [Test]
    public async Task Wenn_eine_Person_ohne_Zustaendigkeit_und_Erwaehnung_gezaehlt_wird_dann_null_und_ein_Mensch_mit_Benutzer_ist_erkennbar()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await welt.GegebenDasRechenbeispielAsync();

        Assert.That(await ZaehleAsync(welt, "entw"), Is.EqualTo(new Kuerzelfolgen(0, 0, 0, Personenart.Agent, false)));
        Assert.That(await ZaehleAsync(welt, "jb"), Is.EqualTo(new Kuerzelfolgen(0, 0, 0, Personenart.Mensch, true)));
    }

    // Eine Zeile je Text: zählt die Aufgabe mit diesem Titel als Erwähnung von @pk (Entscheidung E5: LOWER, dann binär)?
    [TestCase("@pk", 1)]
    [TestCase("@PK", 1)]
    [TestCase("@pk.", 1)]
    [TestCase("Ende @pk", 1)]
    [TestCase("(@pk)", 1)]
    [TestCase("mail@pk", 1)]
    [TestCase("@pk_", 1)]
    [TestCase("@pké", 1)]
    [TestCase("@@pk", 1)]
    [TestCase("@pkx", 0)]
    [TestCase("@pk1", 0)]
    [TestCase("@pkX", 0)]
    [TestCase("@ｐｋ", 0)]
    [TestCase("pk ohne Zeichen", 0)]
    [TestCase("@p k", 0)]
    public async Task Wenn_ein_Titel_gezaehlt_wird_dann_gilt_die_Regel_der_Erwaehnung(string titel, int erwartet)
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await welt.LegeAufgabeAnAsync(welt.Entwicklung, titel);

        var folgen = await ZaehleAsync(welt, "pk");

        Assert.That(folgen.AufgabenMitErwaehnung, Is.EqualTo(erwartet));
    }

    [Test]
    public async Task Wenn_hundert_Aufgaben_mit_langen_Beschreibungen_gezaehlt_werden_dann_genuegt_eine_Abfrage_mit_einer_Zeile()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        var lang = new string('x', 19_990) + " @pk";
        await welt.GegebenVieleAufgabenMitBeschreibungAsync(100, lang);

        var (folgen, abfragen, zeilen) = await welt.ZaehleGemessenAsync("pk");

        Assert.That(folgen.AufgabenMitErwaehnung, Is.EqualTo(100));
        Assert.That((abfragen, zeilen), Is.EqualTo((1L, 1L)));
    }

    private static Task<Kuerzelfolgen> ZaehleAsync(Kuerzelwelt welt, string kuerzel) =>
        welt.InTransaktionAsync(async tx =>
        {
            var repository = new KuerzelwechselRepository();
            var ziel = await repository.SperreZielAsync(tx, kuerzel, default);
            return await repository.ZaehleFolgenAsync(tx, ziel!, default);
        });
}
