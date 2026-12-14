using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testsprache.Superadmin;

namespace KanbanE.AcceptanceTests.Testfaelle.Superadmin;

// I0093 B1393 (R00137 US-2, Angriffsmatrix I0093 S6, PO #93 Zeile 517): gelöschte und archivierte Boards und Aufgaben, die nur dort liegen — `sa` bekommt dieselbe
// Antwort wie mi; nur die verwaiste Aufgabe ohne jede Platzzeile ändert `sa` weiter. Eine verwaiste Aufgabe lässt sich über die API nicht herstellen (kein Weg
// nimmt eine Platzzeile weg), die Welt legt sie über die Datenbank an wie die Testwelten der Zweitplätze.
[TestFixture]
[Category("Akzeptanz")]
public class GeloeschteUndArchivierteBoardsTests
{
    [Test]
    public async Task Wenn_mi_ein_Board_geloescht_hat_dann_bekommt_sa_auf_dem_Board_und_auf_der_Aufgabe_nur_dort_dieselbe_404_wie_mi_und_nichts_aendert_sich()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeGeloeschtesBoardAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    [Test]
    public async Task Wenn_mi_ein_Board_archiviert_hat_dann_bekommt_sa_dieselbe_Antwort_wie_mi_und_findet_es_nur_in_der_Archivliste()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeArchiviertesBoardAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    [Test]
    public async Task Wenn_sa_ein_archiviertes_Board_zurueckholt_dann_gelingt_es_wie_mi_und_das_Board_steht_wieder_im_Umschalter()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeZurueckholenAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_auf_gar_keinem_Board_liegt_dann_aendert_sa_ihren_Fortschritt_und_mi_bekommt_404()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeVerwaisteAufgabeAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }
}
