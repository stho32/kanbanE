using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Aufgaben.Schluessel.SchluesselWelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schluessel;

// R00146 B1495 (Migration 0049, ADR-0100), Angriffsmatrix I0039 I: die Tabelle hält genau einen Schlüssel je Board und genau eine Karte je Schlüssel, binär verglichen, ohne Kaskade.
[TestFixture]
public sealed class SchluesselSchemaTests
{
    private static async Task<(Boardwelt Welt, Guid Aufgabe, int BoardId)> MitKarteAsync()
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var aufgabe = Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", null)));
        return (welt, aufgabe.Id, board.Id);
    }

    private static Task<Guid> ZweiteKarteAsync(Boardwelt welt) =>
        Task.Run(async () => Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Mi, Anfrage("Zweite", null))).Id);

    private static Task FuegeEinAsync(Boardwelt welt, int boardId, string schluessel, Guid aufgabe) =>
        Datenbank.FuehreAusAsync(welt.Verbindung, $"INSERT INTO dbo.AufgabeSchluessel (BoardId, Schluessel, AufgabeId) VALUES ({boardId}, N'{schluessel}', '{aufgabe}');");

    [Test]
    public async Task Wenn_die_Migration_zweimal_eingespielt_wird_dann_bleibt_die_Tabelle_und_der_Journaleintrag_einmal()
    {
        var (welt, _, _) = await MitKarteAsync();
        await using var _ = welt;

        await new MigrationenEinspielen().EinspielenAsync(welt.Verbindung, Boardwelt.Zehn);

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM sys.tables WHERE name = 'AufgabeSchluessel';"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration WHERE Id = 49;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Spalten_und_Namen_gelesen_werden_dann_gibt_es_nur_Board_Schluessel_Karte_und_die_benannten_Constraints_mit_BIN2()
    {
        var (welt, _, _) = await MitKarteAsync();
        await using var _ = welt;

        var spalten = await ZeileAsync(welt,
            "SELECT STRING_AGG(COLUMN_NAME, ',') WITHIN GROUP (ORDER BY ORDINAL_POSITION) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'AufgabeSchluessel';");
        var constraints = await ZeileAsync(welt,
            "SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY name) FROM sys.objects WHERE parent_object_id = OBJECT_ID('dbo.AufgabeSchluessel') AND type IN ('PK','UQ','F','C');");
        var kollation = await ZeileAsync(welt,
            "SELECT collation_name FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AufgabeSchluessel') AND name = 'Schluessel';");

        Assert.That(spalten, Is.EqualTo("BoardId,Schluessel,AufgabeId"));
        Assert.That(constraints, Is.EqualTo("CK_AufgabeSchluessel_Laenge,FK_AufgabeSchluessel_Platz,PK_AufgabeSchluessel,UQ_AufgabeSchluessel_Karte"));
        Assert.That(kollation, Is.EqualTo("Latin1_General_100_BIN2"));
    }

    [Test]
    public async Task Wenn_derselbe_Schluessel_im_selben_Board_ein_zweites_Mal_eingefuegt_wird_dann_scheitert_es_am_PK_mit_2627_und_der_Name_steht_in_der_Meldung()
    {
        var (welt, erste, boardId) = await MitKarteAsync();
        await using var _ = welt;
        var zweite = await ZweiteKarteAsync(welt);
        await FuegeEinAsync(welt, boardId, "k4", erste);

        var fehler = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(welt, boardId, "k4", zweite));
        Assert.DoesNotThrowAsync(() => FuegeEinAsync(welt, boardId, "K4", zweite));

        Assert.That(fehler!.Number, Is.EqualTo(2627));
        Assert.That(fehler.Message, Does.Contain("PK_AufgabeSchluessel"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeSchluessel;"), Is.EqualTo(2), "k4 und K4 sind verschieden");
    }

    [Test]
    public async Task Wenn_eine_Karte_einen_zweiten_Schluessel_bekommt_dann_scheitert_es_an_UQ_Karte_mit_2627()
    {
        var (welt, erste, boardId) = await MitKarteAsync();
        await using var _ = welt;
        await FuegeEinAsync(welt, boardId, "k4", erste);

        var fehler = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(welt, boardId, "k5", erste));

        Assert.That((fehler!.Number, fehler.Message.Contains("UQ_AufgabeSchluessel_Karte")), Is.EqualTo((2627, true)));
    }

    [Test]
    public async Task Wenn_die_Karte_nicht_auf_dem_Board_liegt_oder_nicht_existiert_dann_scheitert_der_Fremdschluessel_mit_547()
    {
        var (welt, erste, boardId) = await MitKarteAsync();
        await using var _ = welt;

        var fremdeKarte = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(welt, boardId + 999, "k4", erste));
        var gibtsNicht = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(welt, boardId, "k4", Guid.NewGuid()));

        Assert.That(fremdeKarte!.Number, Is.EqualTo(547));
        Assert.That(gibtsNicht!.Number, Is.EqualTo(547));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeSchluessel;"), Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Schluessel_leer_ist_dann_scheitert_der_CHECK_mit_547()
    {
        var (welt, erste, boardId) = await MitKarteAsync();
        await using var _ = welt;

        var fehler = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(welt, boardId, "", erste));

        Assert.That(fehler!.Number, Is.EqualTo(547));
    }

    [Test]
    public async Task Wenn_der_Schluessel_256_Einheiten_hat_dann_gelingt_es_und_257_scheitern_ohne_Abschneiden()
    {
        var (welt, erste, boardId) = await MitKarteAsync();
        await using var _ = welt;
        var zweite = await ZweiteKarteAsync(welt);

        await FuegeEinAsync(welt, boardId, new string('x', 256), erste);
        var fehler = Assert.CatchAsync<SqlException>(() => FuegeEinAsync(welt, boardId, new string('y', 257), zweite));

        Assert.That(fehler!.Number, Is.AnyOf(547, 2628, 8152));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeSchluessel;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Karte_samt_Platz_geloescht_werden_soll_dann_verhindert_der_Fremdschluessel_es_und_es_kaskadiert_nichts()
    {
        var (welt, erste, boardId) = await MitKarteAsync();
        await using var _ = welt;
        await FuegeEinAsync(welt, boardId, "k4", erste);

        var fehler = Assert.CatchAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{erste}';"));

        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeSchluessel;"), Is.EqualTo(1));
    }
}
