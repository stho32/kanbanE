using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Einspielwerk;

[TestFixture]
public class AblageMigrationTests
{
    private const string LegeSuperadminUndAblageImStandVorDenAblagezeilenAn = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'sa', N'Superadmin', 1, SYSDATETIMEOFFSET());
        INSERT INTO dbo.Benutzer (Anmeldename, PersonId, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             SELECT N'superadmin', p.Id, 'pbkdf2-sha512$210000$a$b', 1, 0, SYSDATETIMEOFFSET()
               FROM dbo.Person p;
        INSERT INTO dbo.Ablage (Id, Pfad, FestgelegtAm, FestgelegtVonBenutzerId)
             SELECT 1, N'/srv/Ablage/', '2026-12-01T10:00:00+01:00', b.Id
               FROM dbo.Benutzer b;
        """;

    [Test]
    public async Task Wenn_eine_festgelegte_ablage_migriert_wird_dann_behaelt_sie_id_1_und_alle_werte_und_ist_aktuell()
    {
        await using var datenbank = await DatenbankVorDenAblagezeilenAsync(LegeSuperadminUndAblageImStandVorDenAblagezeilenAn);
        var vorher = await ZeileAsync(datenbank);

        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);

        Assert.That(vorher, Does.StartWith("1|/srv/Ablage/|2026-12-01 10:00:00.0000000 +01:00|"));
        Assert.That(await ZeileAsync(datenbank), Is.EqualTo(vorher + "|aktuell"));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Ablage"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_tabelle_leer_migriert_wird_dann_bleibt_sie_leer_und_die_erste_zeile_bekommt_id_1()
    {
        await using var datenbank = await DatenbankVorDenAblagezeilenAsync("SELECT 1");

        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);

        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Ablage"), Is.Zero);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, LegeSuperadminAn + FuegeZeileEin("/srv/a", aktuell: true));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Ablage"), Is.EqualTo(1));
    }

    [TestCase("/srv/b", true, 2601, "UX_Ablage_Aktuell")]
    [TestCase("/srv/a", false, 2627, "UQ_Ablage_Pfad")]
    public async Task Wenn_eine_zweite_aktuelle_zeile_oder_ein_doppelter_pfad_eingefuegt_wird_dann_scheitert_es(string pfad, bool aktuell, int fehlernummer, string schluessel)
    {
        await using var datenbank = await MigrierteDatenbankMitAktuellerZeileAsync("/srv/a");

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, FuegeZeileEin(pfad, aktuell)));

        Assert.That(fehler!.Number, Is.EqualTo(fehlernummer));
        Assert.That(fehler.Message, Does.Contain(schluessel));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Ablage"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_pfad_sich_nur_in_gross_und_kleinschreibung_unterscheidet_dann_nimmt_die_datenbank_beide()
    {
        await using var datenbank = await MigrierteDatenbankMitAktuellerZeileAsync("/srv/a");

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, FuegeZeileEin("/srv/A", aktuell: false));

        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Ablage"), Is.EqualTo(2));
    }

    [TestCase("UPDATE dbo.Ablage SET AbgeloestAm = SYSDATETIMEOFFSET()", 547)]
    [TestCase("UPDATE dbo.Ablage SET AbgeloestVonBenutzerId = FestgelegtVonBenutzerId", 547)]
    [TestCase("UPDATE dbo.Ablage SET FestgelegtVonBenutzerId = 999", 547)]
    public async Task Wenn_eine_abloesung_unvollstaendig_ist_oder_der_benutzer_fehlt_dann_scheitert_es(string sql, int fehlernummer)
    {
        await using var datenbank = await MigrierteDatenbankMitAktuellerZeileAsync("/srv/a");

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, sql));

        Assert.That(fehler!.Number, Is.EqualTo(fehlernummer));
    }

    private const string LegeSuperadminAn = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'sa', N'Superadmin', 1, SYSDATETIMEOFFSET());
        INSERT INTO dbo.Benutzer (Anmeldename, PersonId, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             SELECT N'superadmin', p.Id, 'pbkdf2-sha512$210000$a$b', 1, 0, SYSDATETIMEOFFSET()
               FROM dbo.Person p;
        """;

    private static string FuegeZeileEin(string pfad, bool aktuell)
    {
        var abloesung = "SYSDATETIMEOFFSET(), b.Id";
        if (aktuell)
        {
            abloesung = "NULL, NULL";
        }

        return $"""
            INSERT INTO dbo.Ablage (Pfad, FestgelegtAm, FestgelegtVonBenutzerId, AbgeloestAm, AbgeloestVonBenutzerId)
                 SELECT N'{pfad}', SYSDATETIMEOFFSET(), b.Id, {abloesung}
                   FROM dbo.Benutzer b;
            """;
    }

    private static async Task<Testdatenbank> MigrierteDatenbankMitAktuellerZeileAsync(string pfad)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, LegeSuperadminAn + FuegeZeileEin(pfad, aktuell: true));
        return datenbank;
    }

    private static async Task<string> ZeileAsync(Testdatenbank datenbank)
    {
        var zustand = "";
        var hatAbloesespalte = (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Ablage') AND name = N'AbgeloestAm'"))! == 1;
        if (hatAbloesespalte)
        {
            zustand = (string)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
                "SELECT CASE WHEN AbgeloestAm IS NULL AND AbgeloestVonBenutzerId IS NULL THEN '|aktuell' ELSE '|abgeloest' END FROM dbo.Ablage"))!;
        }

        var werte = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            "SELECT CONCAT(a.Id, '|', a.Pfad, '|', CONVERT(VARCHAR(40), a.FestgelegtAm, 121), '|', p.Kuerzel) FROM dbo.Ablage a JOIN dbo.Benutzer b ON b.Id = a.FestgelegtVonBenutzerId JOIN dbo.Person p ON p.Id = b.PersonId");
        return (string)werte! + zustand;
    }

    private static async Task<Testdatenbank> DatenbankVorDenAblagezeilenAsync(string bestand)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var migrationen = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationDerAblagezeilen = migration.Name.EndsWith("_ablage_zeilen.sql", StringComparison.Ordinal);
            if (istDieMigrationDerAblagezeilen)
            {
                break;
            }

            migrationen.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(migrationen)).EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, bestand);
        return datenbank;
    }
}
