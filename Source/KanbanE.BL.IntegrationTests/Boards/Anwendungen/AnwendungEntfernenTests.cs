using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Boards.Anwendungen;

// B1289 (ADR-0083 Entscheidung 5, PO #78; Angriffsmatrix I0078 H): das Register zählt die Bindungen — aktive und archivierte Boards halten die Anwendung, gelöschte nicht.
[TestFixture]
public sealed class AnwendungEntfernenTests
{
    [Test]
    public async Task Wenn_ein_aktives_und_ein_archiviertes_Board_gebunden_sind_dann_bleibt_die_Anwendung_mit_beiden_Zahlen_und_nichts_wird_geaendert()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);
        var altprojekt = await welt.LegeBoardAnAsync("Altprojekt", welt.Kd);
        await welt.ArchiviereVonHandAsync(altprojekt.Id);
        var vorher = await welt.ZustandAsync();
        var tabellen = await welt.ZeilenallerTabellenAsync();

        var ergebnis = await Pflege(welt).EntfernenAsync(welt.Superadmin, "kd");

        Assert.That(ergebnis, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.gebunden", null, 1, 1)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(tabellen));
    }

    [TestCase(0, 2)]
    [TestCase(3, 0)]
    public async Task Wenn_nur_eine_Sorte_Boards_gebunden_ist_dann_steht_die_andere_Zahl_auf_null(int aktive, int archivierte)
    {
        await using var welt = await Bindungswelt.WeltAsync();
        for (var nr = 0; nr < aktive; nr++)
        {
            await welt.LegeBoardAnAsync($"Aktiv {nr}", welt.Kd);
        }

        for (var nr = 0; nr < archivierte; nr++)
        {
            var board = await welt.LegeBoardAnAsync($"Alt {nr}", welt.Kd);
            await welt.ArchiviereVonHandAsync(board.Id);
        }

        var ergebnis = await Pflege(welt).EntfernenAsync(welt.Superadmin, "kd");

        Assert.That(ergebnis, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.gebunden", null, aktive, archivierte)));
    }

    [Test]
    public async Task Wenn_nur_ein_geloeschtes_Board_gebunden_ist_dann_wird_die_Anwendung_entfernt_und_seine_Bindung_faellt_in_derselben_Transaktion()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        var weg = await welt.LegeBoardAnAsync("Weg", welt.Kd);
        await welt.LoescheVonHandAsync(weg.Id);

        var ergebnis = await Pflege(welt).EntfernenAsync(welt.Superadmin, "kd");

        Assert.That(ergebnis.Fehlercode, Is.Null);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Anwendung WHERE Kuerzel = 'kd';"), Is.Zero);
        Assert.That(await welt.ZustandAsync(), Is.EqualTo("keine Zeilen"));
    }

    [Test]
    public async Task Wenn_die_Anwendung_Herkunft_und_gebunden_ist_dann_hat_die_Herkunft_Vorrang()
    {
        await using var welt = await Aufgaben.Aufgabenherkunft.Herkunftswelt.AnlegenAsync();
        var board = await welt.Lese.Welt.MiLegtAnAsync("Bindungsboard");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"INSERT INTO dbo.BoardAnwendung (BoardId, AnwendungId, GebundenAm, GebundenVonBenutzerId) VALUES ({board.Id}, {welt.Kd}, SYSDATETIMEOFFSET(), {welt.Mi.Id});");
        await welt.Lese.GibHerkunftAsync(welt.Rechnung, welt.Kd, "I0007");
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None);

        var ergebnis = await pflege.EntfernenAsync(welt.Superadmin, "kd");

        Assert.That(ergebnis, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.verwendet", 1)));
    }

    [Test]
    public async Task Wenn_die_Bindung_geloest_ist_dann_laesst_sich_die_Anwendung_entfernen_und_eine_unbekannte_bleibt_unbekannt()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeAsync("entwicklung", "kd");
        var pflege = Pflege(welt);
        Assert.That((await pflege.EntfernenAsync(welt.Superadmin, "kd")).Fehlercode, Is.EqualTo("anwendung.gebunden"));

        await welt.LoeseAsync("entwicklung", "kd");

        Assert.That((await pflege.EntfernenAsync(welt.Superadmin, "kd")).Fehlercode, Is.Null);
        Assert.That((await pflege.EntfernenAsync(welt.Superadmin, "kd")).Fehlercode, Is.EqualTo("anwendung.unbekannt"));
    }

    private static AnwendungsregisterPflegen Pflege(Bindungswelt welt) => new(new AnwendungRepository(welt.Verbindung), welt.Welt.Uhr, Logger.None);
}
