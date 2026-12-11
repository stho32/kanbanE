using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class BoardLoeschenImBrowserTests
{
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task Wenn_Mira_die_Adresse_bestaetigt_dann_verschwindet_Altsystem_ohne_Rueckgaengig(bool ausArchiv, bool mitNachfolgezeile)
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeLoeschenImBrowserAsync(ausArchiv, mitNachfolgezeile);
    }

    [TestCase(0)]
    [TestCase(500)]
    public async Task Wenn_Loeschen_unbestaetigt_bleibt_dann_laesst_Mira_die_Folgen_neu_laden_und_muss_neu_bestaetigen(int status)
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeLoeschwiederholungImBrowserAsync(status);
    }

    [Test]
    public async Task Wenn_Altsystem_geloescht_wird_dann_lesen_offene_Sichten_ohne_Neuladen_nach()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeOffeneSichtenAsync();
    }

    [Test]
    public async Task Wenn_Tom_oder_Jonas_Allgemein_oeffnen_dann_fehlt_die_Gefahrenzone_und_die_API_weist_Loeschen_ab()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeLoeschzoneNurFuerVerwalterAsync();
    }

    [TestCase(true, 401, "anmeldung.erforderlich", "")]
    [TestCase(false, 401, "anmeldung.erforderlich", "")]
    [TestCase(true, 403, "recht.fehlt", "Du darfst dieses Board nicht löschen.")]
    [TestCase(false, 403, "recht.fehlt", "Du darfst dieses Board nicht löschen.")]
    [TestCase(true, 403, "anmeldung.sitzung-erforderlich", "Zum Löschen musst du angemeldet sein.")]
    [TestCase(false, 403, "anmeldung.sitzung-erforderlich", "Zum Löschen musst du angemeldet sein.")]
    [TestCase(true, 404, "board.nicht-gefunden", "Board nicht gefunden.")]
    [TestCase(false, 404, "board.nicht-gefunden", "Board nicht gefunden.")]
    [TestCase(true, 500, "", "Die Folgen konnten nicht geladen werden.")]
    [TestCase(true, 0, "", "Die Folgen konnten nicht geladen werden.")]
    public async Task Wenn_Folgen_oder_Loeschen_abgewiesen_werden_dann_bleibt_die_Maske_mit_einer_Meldung_offen(
        bool folgen, int status, string code, string meldung)
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeLoeschfehlerImBrowserAsync(folgen, status, code, meldung);
    }

    [Test]
    public async Task Wenn_der_Titel_Auszeichnung_enthaelt_dann_bleibt_er_in_Maske_und_Hinweis_Text()
    {
        await Boardloeschung.PruefeTitelImBrowserAsync();
    }
}
