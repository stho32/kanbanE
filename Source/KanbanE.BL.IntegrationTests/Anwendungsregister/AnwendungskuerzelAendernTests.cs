using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using Serilog;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungskuerzelAendernTests
{
    [TestCase(true, true, "anwendung.ausgetauscht")]
    [TestCase(true, false, "anwendung.unbekannt")]
    [TestCase(false, true, "anwendung.unbekannt")]
    public async Task B0828_Wenn_die_gesperrte_Identitaet_vom_gelesenen_Ziel_abweicht_dann_bleibt_das_Register_unveraendert(
        bool istGebunden, bool zielExistiert, string fehler)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var id = await welt.RegistriereAsync("kd", "Aktuelle Anwendung");
        var repository = new AnwendungskuerzelRepository(welt.Welt.Verbindung);
        var kuerzel = zielExistiert ? "kd" : "zz";
        var vorherGelesen = new AnwendungskuerzelZiel(id + 1, new Anwendung(kuerzel, "Frühere Anwendung", null));
        int? bestaetigteAnwendungId = istGebunden ? vorherGelesen.Id : null;

        var ergebnis = await repository.WechsleAsync(vorherGelesen, "kx", welt.Welt.Superadmin.Id,
            welt.Welt.Uhr.GetUtcNow(), default, bestaetigteAnwendungId);

        Assert.That(ergebnis, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen(fehler)));
        Assert.That(await repository.LiesZielAsync("kd", default),
            Is.EqualTo(new AnwendungskuerzelZiel(id, new Anwendung("kd", "Aktuelle Anwendung", null))));
        Assert.That(await repository.IstVergebenAsync("kx", default), Is.False);
    }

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
        var gw = await welt.RegistriereAsync("gw", "gitreviewA");

        var superadmin = welt.Welt.Superadmin;
        var folgen = await interactor.LiesFolgenAsync(superadmin, "kd", "kx", default);
        var leer = await interactor.LiesFolgenAsync(superadmin, "gw", "gx", default);
        Assert.That(folgen, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(2, 2, 1), AnwendungskuerzelAendern.StandVon(id))));
        Assert.That(leer, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(0, 0, 0), AnwendungskuerzelAendern.StandVon(gw))));

        var geheim = await welt.LegeAnAsync(welt.Personal, "Geheim kd:I0099", "Zu erledigen");
        await welt.GibHerkunftAsync(geheim, id, "I0050");
        var alleBoards = await interactor.LiesFolgenAsync(superadmin, "kd", "kx", default);
        Assert.That(alleBoards, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(3, 3, 1), AnwendungskuerzelAendern.StandVon(id))));

        var vorher = await HerkunftAsync(welt.Welt.Verbindung);
        var gewechselt = await interactor.AendereAsync(superadmin, "kd", "kx", true, null, default);
        Assert.That(gewechselt, Is.EqualTo(new AnwendungskuerzelErgebnis.Gewechselt(new("kx", "kanbanD", null), id)));
        Assert.That(await HerkunftAsync(welt.Welt.Verbindung), Is.EqualTo(vorher));
        var neueFolgen = await interactor.LiesFolgenAsync(superadmin, "kx", "ky", default);
        Assert.That(neueFolgen, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(3, 0, 0), AnwendungskuerzelAendern.StandVon(id))));
    }

    [Test]
    public async Task Wenn_der_Stand_nicht_zur_Anwendung_im_Pfad_gehoert_dann_wird_abgewiesen_und_nichts_geschrieben()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var interactor = new AnwendungskuerzelAendern(welt.Welt.Verbindung, welt.Welt.Uhr, protokoll);
        var kd = await welt.RegistriereAsync("kd", "kanbanD");
        var gw = await welt.RegistriereAsync("gw", "gitreviewA");
        var superadmin = welt.Welt.Superadmin;

        var fremd = await interactor.AendereAsync(superadmin, "kd", "kx", true, AnwendungskuerzelAendern.StandVon(gw), default);
        var frei = await interactor.AendereAsync(superadmin, "kd", "kx", true, "*", default);
        var gebunden = await interactor.AendereAsync(superadmin, "kd", "kx", true, AnwendungskuerzelAendern.StandVon(kd), default);

        var ausgetauscht = new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.ausgetauscht");
        Assert.That(fremd, Is.EqualTo(ausgetauscht));
        Assert.That(frei, Is.EqualTo(ausgetauscht));
        Assert.That(gebunden, Is.EqualTo(new AnwendungskuerzelErgebnis.Gewechselt(new("kx", "kanbanD", null), kd)));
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
        var wechsel = await interactor.AendereAsync(benutzer, "kd", "kx", true, null, default);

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
