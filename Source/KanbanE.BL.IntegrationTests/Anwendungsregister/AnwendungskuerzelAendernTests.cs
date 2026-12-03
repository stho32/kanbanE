using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using Serilog;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungskuerzelAendernTests
{
    [Test]
    public async Task Wenn_Herkunft_und_Erwaehnungen_auf_mehreren_Boards_vorkommen_dann_zaehlt_jede_Aufgabe_nur_einmal()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var interactor = new AnwendungskuerzelAendern(welt.Welt.Verbindung, welt.Welt.Uhr, protokoll);
        var id = await welt.RegistriereAsync("kd", "kanbanD");
        var login = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "Zu erledigen");
        var suche = await welt.LegeAnAsync(welt.Entwicklung, "Suche verbessern", "Zu erledigen");
        await welt.GibHerkunftAsync(login, id, "I0007", "I0008");
        await welt.GibHerkunftAsync(suche, id, "I0009");
        await welt.GibBeschreibungAsync(suche, "Siehe KD:I0012, danach kd:I0013.", 2);
        await welt.LegeAnAsync(welt.Entwicklung, "kd:I0010 Export prüfen", "Zu erledigen");
        await welt.LegeAnAsync(welt.Entwicklung, "ckd:I0001 prüfen", "Zu erledigen");
        await welt.LegeAnAsync(welt.Entwicklung, "kd I0007 nachziehen", "Zu erledigen");
        await SetzeBoardinfoAsync(welt);
        await welt.RegistriereAsync("gw", "gitreviewA");

        var superadmin = welt.Welt.Superadmin;
        var folgen = await interactor.LiesFolgenAsync(superadmin, "kd", "kx", default);
        var leer = await interactor.LiesFolgenAsync(superadmin, "gw", "gx", default);
        Assert.That(folgen, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(2, 2, 1))));
        Assert.That(leer, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(0, 0, 0))));

        var geheim = await welt.LegeAnAsync(welt.Personal, "Geheim kd:I0099", "Zu erledigen");
        await welt.GibHerkunftAsync(geheim, id, "I0050");
        var alleBoards = await interactor.LiesFolgenAsync(superadmin, "kd", "kx", default);
        Assert.That(alleBoards, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(3, 3, 1))));

        var vorher = await HerkunftAsync(welt.Welt.Verbindung);
        var gewechselt = await interactor.AendereAsync(superadmin, "kd", "kx", true, default);
        Assert.That(gewechselt, Is.EqualTo(new AnwendungskuerzelErgebnis.Gewechselt(new("kx", "kanbanD", null), id)));
        Assert.That(await HerkunftAsync(welt.Welt.Verbindung), Is.EqualTo(vorher));
        var neueFolgen = await interactor.LiesFolgenAsync(superadmin, "kx", "ky", default);
        Assert.That(neueFolgen, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(3, 0, 0))));
    }

    [TestCase(true, Zugangsart.Key)]
    [TestCase(false, Zugangsart.Sitzung)]
    public async Task A2b_Wenn_Superadmin_mit_Key_oder_kein_Superadmin_dann_wird_vor_dem_SQL_Zugriff_abgewiesen(
        bool istSuperadmin, Zugangsart zugang)
    {
        var benutzer = new AngemeldeterBenutzer(1, "probe", "pr", istSuperadmin, "test", false, Zugang: zugang);
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var interactor = new AnwendungskuerzelAendern("keine Verbindungszeichenfolge", TimeProvider.System, protokoll);

        var folgen = await interactor.LiesFolgenAsync(benutzer, "kd", "kx", default);
        var wechsel = await interactor.AendereAsync(benutzer, "kd", "kx", true, default);

        var abgewiesen = new AnwendungskuerzelErgebnis.Abgewiesen("recht.fehlt");
        Assert.That(folgen, Is.EqualTo(abgewiesen));
        Assert.That(wechsel, Is.EqualTo(abgewiesen));
    }

    private static async Task SetzeBoardinfoAsync(Aufgabenlesewelt welt)
    {
        await using var verbindung = new SqlConnection(welt.Welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.BoardInfo (BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES (@BoardId, N'Release-Notizen: kd:2.1', 1, SYSDATETIMEOFFSET(), @BenutzerId);
            """;
        befehl.Parameters.AddWithValue("@BoardId", welt.Entwicklung.Id);
        befehl.Parameters.AddWithValue("@BenutzerId", welt.Welt.Mi.Id);
        await befehl.ExecuteNonQueryAsync();
    }

    private static Task<object?> HerkunftAsync(string verbindung) =>
        Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(AufgabeId, '|', AnwendungId, '|', Verweis), ',')
                       WITHIN GROUP (ORDER BY AufgabeId, AnwendungId, Verweis)
              FROM dbo.AufgabeHerkunft;
            """);
}
