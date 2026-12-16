using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testsprache.Superadmin;

namespace KanbanE.AcceptanceTests.Testfaelle.Superadmin;

// I0093 B1393 (R00137 US-2, Angriffsmatrix I0093 S6), nachgeführt in I0128 B1861 (ADR-0123 Nachtrag, PO #128 Zeilen 591 bis 593): gelöschte und archivierte Boards — `sa` bekommt auf
// den Wegen des Boards dieselbe Antwort wie mi. Eine Aufgabe nur auf einem gelöschten Board oder auf gar keinem Board ist „ohne Board“: ihr Anleger und `sa` ändern und lesen sie, eine
// dritte Person bekommt 404 wie für eine unbekannte GUID. Eine Aufgabe auf gar keinem Board lässt sich über die API nicht herstellen (kein Weg nimmt eine Platzzeile weg), die Welt legt
// sie über die Datenbank an wie die Testwelten der Zweitplätze.
[TestFixture]
[Category("Akzeptanz")]
public class GeloeschteUndArchivierteBoardsTests
{
    [Test]
    public async Task Wenn_mi_ein_Board_geloescht_hat_dann_bekommt_sa_auf_dem_Board_dieselbe_404_wie_mi_und_die_Aufgabe_nur_dort_lesen_und_aendern_Anleger_und_sa_nicht_aber_Dritte()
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
    public async Task Wenn_eine_Aufgabe_auf_gar_keinem_Board_liegt_dann_aendern_ihr_Anleger_und_sa_den_Fortschritt_und_eine_dritte_Person_bekommt_404()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeVerwaisteAufgabeAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_die_Aufgabenwege_an_Aufgaben_ohne_Board_ruft_dann_gelingen_sie_an_der_eigenen_und_sind_an_der_fremden_wie_unbekannt(bool ueberKey)
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeAufgabenwegeAsync(ueberKey);

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    [Test]
    public async Task Wenn_mi_Aufgaben_ohne_Board_sammelt_dann_meldet_der_Fehler_den_ersten_unzulaessigen_Eintrag_gleich_fuer_fremde_und_unbekannte()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeSammelwegAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    [Test]
    public async Task Wenn_sa_Aufgaben_ohne_Board_liest_und_aendert_dann_gelingt_es()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new AufgabenOhneAktivesBoard(sa).PruefeSuperadminAnAufgabenOhneBoardAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }
}
