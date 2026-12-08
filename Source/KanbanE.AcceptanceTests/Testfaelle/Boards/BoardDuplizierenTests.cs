using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardDuplizierenTests
{
    [Test]
    public async Task Wenn_Mira_ihr_Board_dupliziert_dann_startet_ein_neues_Projekt_und_die_Vorlage_bleibt_gleich()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await fall.WennMiraDieVorlageDupliziertAsync();
        await fall.DannGibtEsEinNeuesProjektUndDieVorlageIstUnveraendertAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Koerper_zu_gross_ist_dann_entsteht_keine_Kopie(bool gestueckelt)
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await fall.WennMiraMitZuGrossemKoerperDupliziertAsync(gestueckelt);
        await fall.DannWirdDieZuGrosseAnfrageAbgewiesenAsync();
    }
}
