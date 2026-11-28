using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anlegen;

[TestFixture]
public class BenutzerEinfuegenTests
{
    [Test]
    public async Task Wenn_person_und_benutzer_jb_eingefuegt_werden_dann_muss_jb_sein_passwort_ersetzen_ist_kein_superadmin_und_traegt_den_handelnden()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);

        var ausgang = await repository.LegeBenutzerMitPersonAnAsync(Jb(superadmin), CancellationToken.None);

        Assert.That(ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        var zeile = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, $"""
            SELECT CONCAT(b.Anmeldename, '|', p.Kuerzel, '|', p.Name, '|', p.Art, '|', p.AngelegtVonBenutzerId, '|', b.AngelegtVonBenutzerId, '|', b.IstSuperadmin, '|', b.MussPasswortAendern, '|', b.PasswortHash)
              FROM dbo.Benutzer b
              JOIN dbo.Person p ON p.Id = b.PersonId
             WHERE b.Anmeldename = N'jb'
            """);
        Assert.That(zeile, Is.EqualTo($"jb|jb|Jonas Bauer|1|{superadmin.Id}|{superadmin.Id}|0|1|{GestelltesPasswortverfahren.FesterHash.Wert}"));
    }

    [TestCase("us_english")]
    [TestCase("Deutsch")]
    public async Task Wenn_kuerzel_oder_anmeldename_vergeben_sind_dann_wird_die_verletzung_in_jeder_sprache_dem_schluessel_zugeordnet_und_es_bleibt_nichts(string sprache)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var repository = new BenutzerRepository(Anlegebestand.MitSprache(datenbank.Verbindungszeichenfolge, sprache));
        await repository.LegeBenutzerMitPersonAnAsync(Jb(superadmin), CancellationToken.None);

        var gleichesKuerzel = await repository.LegeBenutzerMitPersonAnAsync(Neu(superadmin, "jonas", "jb"), CancellationToken.None);
        var gleicherAnmeldename = await repository.LegeBenutzerMitPersonAnAsync(Neu(superadmin, "JB", "jb2"), CancellationToken.None);
        var beides = await repository.LegeBenutzerMitPersonAnAsync(Neu(superadmin, "JB", "jb"), CancellationToken.None);

        Assert.That(gleichesKuerzel, Is.EqualTo(Anlegeausgang.KuerzelVergeben));
        Assert.That(gleicherAnmeldename, Is.EqualTo(Anlegeausgang.AnmeldenameVergeben));
        Assert.That(beides, Is.EqualTo(Anlegeausgang.KuerzelVergeben));
        Assert.That(await Anlegebestand.AnzahlPersonenAsync(datenbank, "jb2"), Is.EqualTo(0), "die Person des abgewiesenen Anmeldenamens rollt zurück");
        Assert.That(await Anlegebestand.AnzahlBenutzerAsync(datenbank, "jonas"), Is.EqualTo(0));
        Assert.That(await Anlegebestand.AnzahlPersonenOhneBenutzerAsync(datenbank), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_ein_anderer_eindeutiger_schluessel_verletzt_wird_dann_ist_es_eine_ausnahme_und_kein_vergeben()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "CREATE UNIQUE INDEX UX_Haken ON dbo.Person (Name)");
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        await repository.LegeBenutzerMitPersonAnAsync(Jb(superadmin), CancellationToken.None);

        var ausnahme = Assert.ThrowsAsync<SqlException>(() => repository.LegeBenutzerMitPersonAnAsync(Neu(superadmin, "jonas", "jo"), CancellationToken.None));

        Assert.That(ausnahme!.Number, Is.EqualTo(2601));
        Assert.That(await Anlegebestand.AnzahlBenutzerAsync(datenbank, "jonas"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_das_einfuegen_des_benutzers_nach_der_person_scheitert_dann_rollt_die_person_mit_zurueck()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            CREATE TRIGGER dbo.Haken_NachDerPerson ON dbo.Benutzer AFTER INSERT AS
            BEGIN
                THROW 50001, N'Haken zwischen Person und Benutzer', 1;
            END;
            """);
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);

        var ausnahme = Assert.ThrowsAsync<SqlException>(() => repository.LegeBenutzerMitPersonAnAsync(Jb(superadmin), CancellationToken.None));

        Assert.That(ausnahme!.Number, Is.EqualTo(50001));
        Assert.That(await Anlegebestand.AnzahlPersonenAsync(datenbank, "jb"), Is.EqualTo(0));
        Assert.That(await Anlegebestand.AnzahlPersonenOhneBenutzerAsync(datenbank), Is.EqualTo(0));
    }

    private static NeuerBenutzer Jb(AngemeldeterBenutzer superadmin)
    {
        return Neu(superadmin, "jb", "jb");
    }

    private static NeuerBenutzer Neu(AngemeldeterBenutzer superadmin, string anmeldename, string kuerzel)
    {
        return new NeuerBenutzer(new Benutzerangaben(anmeldename, kuerzel, "Jonas Bauer"), GestelltesPasswortverfahren.FesterHash, superadmin.Id, Anlegebestand.Jetzt);
    }
}
