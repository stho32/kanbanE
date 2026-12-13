using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Transkripterfassung;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Transkripterfassung;

// B0962 (R00098 K4): der geltende Wert eines Boards nur für den, der es lesen darf; ein fremdes und ein unbekanntes Board bekommen dieselbe Antwort.
[TestFixture]
public sealed class BoardTranskriptLesenTests
{
    [Test]
    public async Task Wenn_ein_Mitglied_sein_Board_fragt_dann_kommen_Wert_und_Quelle_und_fuer_ein_fremdes_oder_unbekanntes_Board_null()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var entwicklung = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var personal = await welt.LegeBoardAnAsync(welt.Xa, "Personal");
        await welt.GibAsync(entwicklung, welt.Tk, Boardstufe.Eingeladen);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({personal.Id}, 1, SYSDATETIMEOFFSET(), {welt.Xa.Id});
            """);
        var lesen = new BoardTranskriptLesen(welt.Verbindung);
        await new TranskriptvorgabeSetzen(welt.Verbindung, welt.Uhr, Logger.None).SetzeAsync(welt.Sa, false);

        var vonMi = await lesen.LiesAsync(welt.Mi, "entwicklung");
        var vonEingeladenem = await lesen.LiesAsync(welt.Tk, "entwicklung");
        var miAnPersonal = await lesen.LiesAsync(welt.Mi, "personal");
        var miAnUnbekanntem = await lesen.LiesAsync(welt.Mi, "gibt-es-nicht");
        var saAnPersonal = await lesen.LiesAsync(welt.Sa, "personal");

        Assert.That(vonMi, Is.EqualTo(new WirksamerTranskriptwert(false, Transkriptquelle.Vorgabe, false)));
        Assert.That(vonEingeladenem, Is.EqualTo(vonMi), "Leserecht genügt");
        Assert.That((miAnPersonal, miAnUnbekanntem), Is.EqualTo(((WirksamerTranskriptwert?)null, (WirksamerTranskriptwert?)null)), "ohne Leserecht wie unbekannt");
        Assert.That(saAnPersonal, Is.EqualTo(new WirksamerTranskriptwert(true, Transkriptquelle.Board, false)), "Positivkontrolle: der Superadmin sieht „Personal“ mit dem Wert des Boards");
    }

    [Test]
    public async Task Wenn_die_Vorgabe_gelesen_wird_dann_gleicht_sie_dem_Stand_im_Repository()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var lesen = new TranskriptvorgabeLesen(welt.Verbindung);
        var vorher = await lesen.LiesAsync();

        await new TranskriptvorgabeSetzen(welt.Verbindung, welt.Uhr, Logger.None).SetzeAsync(welt.Sa, false);

        Assert.That(vorher, Is.EqualTo(new Transkriptvorgabestand(true, null, null)));
        Assert.That(await lesen.LiesAsync(), Is.EqualTo(new Transkriptvorgabestand(false, Rechtewelt.Zehn, new Transkriptsetzer(welt.Sa.Id, "sa"))));
    }
}
