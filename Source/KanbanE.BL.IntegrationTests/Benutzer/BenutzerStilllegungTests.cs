using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Stilllegung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer;

// B0407: Spalte GeloeschtAm mit Bedingung für den Superadmin, Sperre des Ziels, Zeile stilllegen (ADR-0043, Matrix I3).
[TestFixture]
public sealed class BenutzerStilllegungTests
{
    private const int CheckBedingungVerletzt = 547;
    private const int SperrfristAbgelaufen = 1222;
    private static readonly DateTimeOffset Loeschzeit = new(2026, 12, 2, 11, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_die_Migration_eingespielt_ist_dann_traegt_Benutzer_GeloeschtAm_leer_und_Person_StillgelegtAm_leer()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();

        var spalten = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(c.object_id), '.', c.name, '|', t.name, '|', c.is_nullable), ';')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(c.object_id))
              FROM sys.columns c
              JOIN sys.types t ON t.user_type_id = c.user_type_id
             WHERE (c.object_id = OBJECT_ID(N'dbo.Benutzer') AND c.name = N'GeloeschtAm')
                OR (c.object_id = OBJECT_ID(N'dbo.Person') AND c.name = N'StillgelegtAm');
            """);
        var nochLeer = await Datenbank.ZaehleAsync(welt.Verbindung, """
            SELECT COUNT(*)
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE b.GeloeschtAm IS NULL
               AND p.StillgelegtAm IS NULL;
            """);

        Assert.That(spalten, Is.EqualTo("Benutzer.GeloeschtAm|datetimeoffset|1;Person.StillgelegtAm|datetimeoffset|1"));
        Assert.That(nochLeer, Is.EqualTo(8), "alle acht Benutzer der Welt sind weder gelöscht noch stillgelegt");
    }

    [Test]
    public async Task Wenn_GeloeschtAm_direkt_auf_den_Superadmin_gesetzt_wird_dann_scheitert_es_an_der_Bedingung_und_bei_jb_gelingt_es()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung,
            "UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE IstSuperadmin = 1;"));
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {welt.Jb.Id};");

        Assert.That(fehler!.Number, Is.EqualTo(CheckBedingungVerletzt));
        Assert.That(fehler.Message, Does.Contain("CK_Benutzer_Superadmin_nicht_geloescht"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Benutzer WHERE GeloeschtAm IS NOT NULL;"),
            Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Migrationen_ein_zweites_Mal_laufen_dann_aendert_sich_nichts()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var vorher = await SchemaAsync(welt.Verbindung);

        var bericht = await new MigrationenEinspielen().EinspielenAsync(welt.Verbindung, DateTimeOffset.Now);

        Assert.That(bericht.AnzahlEingespielt, Is.EqualTo(0));
        Assert.That(await SchemaAsync(welt.Verbindung), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_jb_gesperrt_wird_dann_kommen_Id_Person_Name_und_Zustand_und_ein_zweiter_Sperrer_wartet_bis_zum_Ende()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new BenutzerRepository(welt.Verbindung);
        var sql = new SqlZugriff();
        await using var erste = new SqlConnection(welt.Verbindung);
        await erste.OpenAsync();
        await using var ersteTransaktion = (SqlTransaction)await erste.BeginTransactionAsync();

        var ziel = await repository.SperreNachKuerzelAsync(new SqlTransaktion(erste, ersteTransaktion), "jb", default);
        var zweiterWaehrendDerSperre = Assert.ThrowsAsync<SqlException>(() => sql.MitVerbindungAsync(welt.Verbindung, verbindung =>
            verbindung.InTransaktionAsync(async tx =>
            {
                await tx.FuehreAusAsync("SET LOCK_TIMEOUT 300;", [], default);
                return await repository.SperreNachKuerzelAsync(tx, "jb", default);
            }, default)));
        await ersteTransaktion.CommitAsync();
        var zweiterDanach = await sql.MitVerbindungAsync(welt.Verbindung, verbindung =>
            verbindung.InTransaktionAsync(tx => repository.SperreNachKuerzelAsync(tx, "jb", default), default));

        Assert.That(ziel, Is.EqualTo(new Loeschziel(welt.Jb.Id, welt.Jb.EigenePersonId!.Value, "jb", "Jonas Bauer", IstSuperadmin: false,
            IstGeloescht: false)));
        Assert.That(zweiterWaehrendDerSperre!.Number, Is.EqualTo(SperrfristAbgelaufen), "die Zeile ist mit UPDLOCK gehalten");
        Assert.That(zweiterDanach, Is.EqualTo(ziel), "Positivkontrolle: nach dem Ende der ersten Transaktion gelingt die Sperre");
    }

    [Test]
    public async Task Wenn_der_Superadmin_oder_ein_Geloeschter_gesperrt_wird_dann_traegt_das_Ziel_diesen_Zustand()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new BenutzerRepository(welt.Verbindung);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {welt.Tk.Id};");

        var sa = await InTransaktionAsync(welt.Verbindung, tx => repository.SperreNachKuerzelAsync(tx, "sa", default));
        var tk = await InTransaktionAsync(welt.Verbindung, tx => repository.SperreNachKuerzelAsync(tx, "tk", default));

        Assert.That((sa!.IstSuperadmin, sa.IstGeloescht), Is.EqualTo((true, false)));
        Assert.That((tk!.IstSuperadmin, tk.IstGeloescht, tk.Name), Is.EqualTo((false, true, "Tom Kraus")));
    }

    [TestCase("zz")]
    [TestCase("JB")]
    [TestCase("../")]
    [TestCase("abcdefghi")]
    [TestCase("j\u0000b")]
    [TestCase("")]
    public async Task Wenn_das_Kuerzel_unbekannt_oder_formfalsch_ist_dann_ist_das_Ziel_unbekannt(string kuerzel)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new BenutzerRepository(welt.Verbindung);

        var ziel = await InTransaktionAsync(welt.Verbindung, tx => repository.SperreNachKuerzelAsync(tx, kuerzel, default));

        Assert.That(ziel, Is.Null);
    }

    [TestCase("JB")]
    [TestCase("../")]
    [TestCase("abcdefghi")]
    [TestCase("j\u0000b")]
    public async Task Wenn_das_Kuerzel_formfalsch_ist_dann_laeuft_keine_Abfrage(string kuerzel)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new BenutzerRepository(welt.Verbindung);

        // Ohne Tabellen scheitert jede Abfrage (Fehler 208); ein formfalsches Kürzel kommt ohne Abfrage zurück.
        var ziel = await InTransaktionAsync(welt.Verbindung, async tx =>
        {
            await tx.FuehreAusAsync("EXEC sp_rename N'dbo.Person', N'PersonVerborgen';", [], default);
            var gefunden = await repository.SperreNachKuerzelAsync(tx, kuerzel, default);
            await tx.FuehreAusAsync("EXEC sp_rename N'dbo.PersonVerborgen', N'Person';", [], default);
            return gefunden;
        });
        var mitAbfrage = Assert.ThrowsAsync<SqlException>(() => InTransaktionAsync(welt.Verbindung, async tx =>
        {
            await tx.FuehreAusAsync("EXEC sp_rename N'dbo.Person', N'PersonVerborgen';", [], default);
            return await repository.SperreNachKuerzelAsync(tx, "zz", default);
        }));

        Assert.That(ziel, Is.Null);
        Assert.That(mitAbfrage!.Number, Is.EqualTo(208), "Positivkontrolle: ein formrichtiges Kürzel fragt die Datenbank");
    }

    [Test]
    public async Task Wenn_jb_zweimal_markiert_wird_dann_gilt_die_erste_Zeit_und_der_zweite_Aufruf_aendert_nichts()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var repository = new BenutzerRepository(welt.Verbindung);

        var erstes = await InTransaktionAsync(welt.Verbindung, tx => repository.MarkiereGeloeschtAsync(tx, welt.Jb.Id, Loeschzeit, default));
        var zweites = await InTransaktionAsync(welt.Verbindung,
            tx => repository.MarkiereGeloeschtAsync(tx, welt.Jb.Id, Loeschzeit.AddHours(1), default));

        Assert.That((erstes, zweites), Is.EqualTo((true, false)));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT GeloeschtAm FROM dbo.Benutzer WHERE Id = {welt.Jb.Id};"),
            Is.EqualTo(Loeschzeit));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Benutzer WHERE GeloeschtAm IS NOT NULL;"),
            Is.EqualTo(1), "nur jb ist markiert");
    }

    private static Task<T> InTransaktionAsync<T>(string verbindung, Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(aktion, default));

    private static async Task<string> SchemaAsync(string verbindung)
    {
        var schema = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(
                       (SELECT STRING_AGG(CONCAT(OBJECT_NAME(object_id), '.', name), ',') WITHIN GROUP (ORDER BY object_id, column_id)
                          FROM sys.columns
                         WHERE object_id IN (OBJECT_ID(N'dbo.Benutzer'), OBJECT_ID(N'dbo.Person'))),
                       '|',
                       (SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY name)
                          FROM sys.check_constraints));
            """);
        return (string)schema!;
    }
}
