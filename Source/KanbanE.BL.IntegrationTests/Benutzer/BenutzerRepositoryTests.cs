using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Benutzer;

[TestFixture]
public class BenutzerRepositoryTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    private static readonly Passworthash Hash = new("pbkdf2-sha512$210000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=");

    [Test]
    public async Task Wenn_der_superadmin_zum_ersten_mal_angelegt_wird_dann_entstehen_eine_benutzerzeile_und_eine_sitzung()
    {
        await using var datenbank = await LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var sitzung = Sitzungswert.StelleAus(Zufall(1), Beginn);
        var vorherVorhanden = await repository.IstSuperadminVorhandenAsync(CancellationToken.None);

        var ergebnis = await repository.LegeSuperadminMitSitzungAnAsync(Hash, sitzung, CancellationToken.None);

        Assert.That(vorherVorhanden, Is.False);
        Assert.That(ergebnis, Is.EqualTo(Festlegeergebnis.Festgelegt));
        Assert.That(await repository.IstSuperadminVorhandenAsync(CancellationToken.None), Is.True);
        var zeile = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            "SELECT CONCAT(b.Anmeldename, '|', p.Kuerzel, '|', p.Name, '|', p.Art, '|', ISNULL(CAST(p.AngelegtVonBenutzerId AS VARCHAR(10)), 'keiner'), '|', b.PasswortHash, '|', b.IstSuperadmin, '|', b.MussPasswortAendern) FROM dbo.Benutzer b JOIN dbo.Person p ON p.Id = b.PersonId");
        Assert.That(zeile, Is.EqualTo($"superadmin|sa|Superadmin|1|keiner|{Hash.Wert}|1|0"));
        var gespeicherteSitzung = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            "SELECT CONCAT(s.IdHash, '|', b.Anmeldename) FROM dbo.Sitzung s JOIN dbo.Benutzer b ON b.Id = s.BenutzerId");
        Assert.That(gespeicherteSitzung, Is.EqualTo($"{sitzung.IdHash}|superadmin"));
    }

    [Test]
    public async Task Wenn_der_superadmin_schon_besteht_dann_ist_ein_zweiter_aufruf_abgeschlossen_ohne_neue_zeile()
    {
        await using var datenbank = await LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await repository.LegeSuperadminMitSitzungAnAsync(Hash, Sitzungswert.StelleAus(Zufall(1), Beginn), CancellationToken.None);

        var zweiter = await repository.LegeSuperadminMitSitzungAnAsync(new Passworthash("anderer"), Sitzungswert.StelleAus(Zufall(2), Beginn), CancellationToken.None);

        Assert.That(zweiter, Is.EqualTo(Festlegeergebnis.Abgeschlossen));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Sitzung"), Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT PasswortHash FROM dbo.Benutzer"), Is.EqualTo(Hash.Wert));
    }

    [Test]
    public async Task Wenn_der_unique_index_fehlt_dann_haelt_die_pruefung_im_insert_allein_den_zweiten_superadmin_ab()
    {
        await using var datenbank = await LeereDatenbankAsync();
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "DROP INDEX UX_Benutzer_EinSuperadmin ON dbo.Benutzer");
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "ALTER TABLE dbo.Benutzer DROP CONSTRAINT UQ_Benutzer_Anmeldename");
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await repository.LegeSuperadminMitSitzungAnAsync(Hash, Sitzungswert.StelleAus(Zufall(1), Beginn), CancellationToken.None);

        var zweiter = await repository.LegeSuperadminMitSitzungAnAsync(new Passworthash("anderer"), Sitzungswert.StelleAus(Zufall(2), Beginn), CancellationToken.None);

        Assert.That(zweiter, Is.EqualTo(Festlegeergebnis.Abgeschlossen));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zwischen_pruefung_und_anlegen_ein_anderer_superadmin_entsteht_dann_wird_die_indexverletzung_abgeschlossen_ohne_ausnahme()
    {
        await using var datenbank = await LeereDatenbankAsync();
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            CREATE TRIGGER dbo.Wettlauf_Haken ON dbo.Benutzer INSTEAD OF INSERT AS
            BEGIN
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                VALUES (N'gw', N'Gewinner', 1, SYSDATETIMEOFFSET());
                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                VALUES (SCOPE_IDENTITY(), N'gewinner', 'gewinner', 1, 0, SYSDATETIMEOFFSET());
                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                SELECT PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm FROM inserted;
            END;
            """);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);

        var ergebnis = await repository.LegeSuperadminMitSitzungAnAsync(Hash, Sitzungswert.StelleAus(Zufall(1), Beginn), CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(Festlegeergebnis.Abgeschlossen));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Sitzung"), Is.EqualTo(0));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person"), Is.EqualTo(0), "die Person des Verlierers rollt mit zurück");
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer WHERE PasswortHash = 'pbkdf2-sha512$210000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40='"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_eine_sitzung_nach_idhash_gelesen_wird_dann_kommen_benutzer_und_zeiten_und_ein_unbekannter_idhash_liefert_keine()
    {
        await using var datenbank = await LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var sitzung = Sitzungswert.StelleAus(Zufall(1), Beginn);
        await repository.LegeSuperadminMitSitzungAnAsync(Hash, sitzung, CancellationToken.None);

        var gelesen = await repository.LiesSitzungAsync(sitzung.IdHash, CancellationToken.None);
        var unbekannt = await repository.LiesSitzungAsync(Sitzungswert.IdHashVon("erfunden"), CancellationToken.None);

        var superadminId = (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE IstSuperadmin = 1"))!;
        var person = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'sa'");
        Assert.That(gelesen, Is.EqualTo(new GespeicherteSitzung(superadminId, "superadmin", "sa", true, Beginn, sitzung.Ablauf, false, person)));
        Assert.That(unbekannt, Is.Null);
    }

    [Test]
    public async Task Wenn_zuletzt_gesehen_vermerkt_wird_dann_liest_die_sitzung_den_neuen_zeitpunkt()
    {
        await using var datenbank = await LeereDatenbankAsync();
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var sitzung = Sitzungswert.StelleAus(Zufall(1), Beginn);
        await repository.LegeSuperadminMitSitzungAnAsync(Hash, sitzung, CancellationToken.None);

        await repository.VermerkeZuletztGesehenAsync(sitzung.IdHash, Beginn.AddHours(3), CancellationToken.None);

        var gelesen = await repository.LiesSitzungAsync(sitzung.IdHash, CancellationToken.None);
        Assert.That(gelesen?.ZuletztGesehen, Is.EqualTo(Beginn.AddHours(3)));
        Assert.That(gelesen?.Ablauf, Is.EqualTo(sitzung.Ablauf));
    }

    internal static byte[] Zufall(int saat)
    {
        return Enumerable.Range(saat, Sitzungswert.ZufallInByte).Select(wert => (byte)wert).ToArray();
    }

    internal static async Task<Testdatenbank> LeereDatenbankAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        return datenbank;
    }
}
