using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardDuplizierenTests
{
    [Test]
    public async Task Wenn_Mira_ihr_Board_dupliziert_dann_startet_ein_neues_Projekt_und_die_Vorlage_bleibt_gleich()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync(mitInhalt: true);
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

    [Test]
    public async Task Wenn_die_Vorlage_nur_gesehen_oder_per_Key_aufgerufen_wird_dann_bleibt_sie_einzig()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await fall.DannDarfNurEinAdministratorMitSitzungDuplizierenAsync();
    }

    [Test]
    public async Task Wenn_Mira_den_Titel_eingibt_dann_gelten_Formgrenzen_und_die_Adresse_bleibt_eindeutig()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await fall.DannGeltenFormgrenzenUndAdressregelAsync();
    }

    [Test]
    [Explicit("Zeitmessung außerhalb des Worktree-Gates")]
    public async Task Messe_20_Kopien_einer_Vorlage_mit_100_Spalten()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync(mitInhalt: true);
        await fall.MesseKopierenAsync();
    }
}
