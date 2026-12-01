using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anlegen;

[TestFixture]
public class BenutzerAngelegtEreignisTests
{
    private const string Marke = "Marke-7f3a-Passwort";

    [Test]
    public async Task Wenn_der_superadmin_jb_anlegt_dann_genau_eine_zeile_benutzer_angelegt_mit_ihm_als_handelndem_und_dem_kuerzel_ohne_geheimnis()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var verfahren = new GestelltesPasswortverfahren();
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), verfahren, new GestellteUhr(Anlegebestand.Jetzt));

        var ergebnis = await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jb", "jb", "Jonas Bauer", Marke));

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        var zeilen = await EreigniszeilenAsync(datenbank);
        var jbId = (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'jb'"))!;
        Assert.That(zeilen, Is.EqualTo(new[] { $"benutzer.angelegt|{jbId}|{superadmin.Id}|{{\"kuerzel\":\"jb\"}}|{Anlegebestand.Jetzt:O}" }));
        var mitGeheimnis = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, $"""
            SELECT COUNT(*)
              FROM dbo.BenutzerEreignis
             WHERE CONCAT(Art, AlterWert, NeuerWert) LIKE N'%Marke%'
                OR CONCAT(Art, AlterWert, NeuerWert) LIKE N'%{GestelltesPasswortverfahren.FesterHash.Wert}%'
                OR CONCAT(Art, AlterWert, NeuerWert) LIKE N'%Jonas%'
            """);
        Assert.That(mitGeheimnis, Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_kuerzel_oder_anmeldename_vergeben_sind_dann_entsteht_keine_zweite_zeile_und_keine_person()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new GestelltesPasswortverfahren(), new GestellteUhr(Anlegebestand.Jetzt));
        await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jb", "jb", "Jonas Bauer", Marke));
        var personenVorher = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person");

        var kuerzel = await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jonas", "jb", "Jonas Berger", Marke));
        var anmeldename = await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("JB", "jb2", "Jonas Berger", Marke));

        Assert.That((kuerzel.Ausgang, anmeldename.Ausgang), Is.EqualTo((Anlegeausgang.KuerzelVergeben, Anlegeausgang.AnmeldenameVergeben)));
        Assert.That(await EreigniszeilenAsync(datenbank), Has.Count.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person"), Is.EqualTo(personenVorher));
    }

    [Test]
    public async Task Wenn_das_schreiben_der_historie_scheitert_dann_rollt_die_anlage_zurueck_und_ein_erneutes_anlegen_gelingt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadmin = await Anlegebestand.RichteSuperadminEinAsync(datenbank);
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new GestelltesPasswortverfahren(), new GestellteUhr(Anlegebestand.Jetzt));
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            CREATE TRIGGER dbo.TR_Probe_HistorieScheitert
                ON dbo.BenutzerEreignis
               AFTER INSERT
            AS
            BEGIN
                THROW 50099, N'Probe: Historie scheitert', 1;
            END;
            """);

        var fehler = Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(
            () => anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jb", "jb", "Jonas Bauer", Marke)));
        var benutzerNachFehler = await Anlegebestand.AnzahlBenutzerAsync(datenbank, "jb");
        var personenNachFehler = await Anlegebestand.AnzahlPersonenAsync(datenbank, "jb");
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "DROP TRIGGER dbo.TR_Probe_HistorieScheitert");
        var erneut = await anlegen.AnlegenAsync(superadmin, new Benutzerrohangaben("jb", "jb", "Jonas Bauer", Marke));

        Assert.That(fehler!.Number, Is.EqualTo(50099), "Positivkontrolle: die Historie wurde geschrieben und scheiterte");
        Assert.That((benutzerNachFehler, personenNachFehler), Is.EqualTo((0, 0)));
        Assert.That(erneut.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        Assert.That(await EreigniszeilenAsync(datenbank), Has.Count.EqualTo(1));
    }

    private static async Task<List<string>> EreigniszeilenAsync(Testdatenbank datenbank)
    {
        var zeilen = new List<string>();
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT Art, BetroffenerBenutzerId, BenutzerId, NeuerWert, Zeitpunkt
              FROM dbo.BenutzerEreignis
             WHERE Art = 'benutzer.angelegt'
            """;
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            zeilen.Add($"{leser.GetString(0)}|{leser.GetInt32(1)}|{leser.GetInt32(2)}|{leser.GetString(3)}|{leser.GetDateTimeOffset(4):O}");
        }

        return zeilen;
    }
}
