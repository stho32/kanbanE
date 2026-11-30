using KanbanE.BL.Migrationen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Einspielwerk;

[TestFixture]
public class MigrationenEinspielenTests
{
    [Test]
    public async Task Wenn_die_datenbank_leer_ist_dann_stehen_alle_migrationen_des_programms_im_journal()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var erwartete = new MigrationenAusRessourcen().Lesen();
        var zeitpunkt = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(1));

        var bericht = await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, zeitpunkt);

        Assert.That(bericht.AnzahlEingespielt, Is.EqualTo(erwartete.Anzahl));

        var journal = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);
        Assert.That(journal, Has.Count.EqualTo(erwartete.Anzahl));
        for (var index = 0; index < erwartete.Anzahl; index++)
        {
            Assert.That(journal[index].Nummer, Is.EqualTo(erwartete[index].Nummer));
            Assert.That(journal[index].Name, Is.EqualTo(erwartete[index].Name));
            Assert.That(journal[index].Pruefsumme, Is.EqualTo(erwartete[index].Pruefsumme));
            Assert.That(journal[index].EingespieltAm, Is.EqualTo(zeitpunkt));
        }
    }

    [Test]
    public async Task Wenn_zweimal_eingespielt_wird_dann_bleiben_das_journal_und_seine_zeitpunkte_unveraendert()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ersterZeitpunkt = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(1));
        var zweiterZeitpunkt = ersterZeitpunkt.AddHours(2);
        var einspielwerk = new MigrationenEinspielen();

        await einspielwerk.EinspielenAsync(datenbank.Verbindungszeichenfolge, ersterZeitpunkt);
        var nachErstemLauf = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);
        var zweiterBericht = await einspielwerk.EinspielenAsync(datenbank.Verbindungszeichenfolge, zweiterZeitpunkt);
        var nachZweitemLauf = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(zweiterBericht.AnzahlEingespielt, Is.EqualTo(0));
        Assert.That(nachZweitemLauf, Has.Count.EqualTo(nachErstemLauf.Count));
        for (var index = 0; index < nachErstemLauf.Count; index++)
        {
            Assert.That(nachZweitemLauf[index], Is.EqualTo(nachErstemLauf[index]));
        }
    }

    [TestCase("Server=127.0.0.1,9;User Id=u;Password=Geheim-77;Connect Timeout=abc")]
    [TestCase("Server=127.0.0.1,9;User Id=u;Password=Geheim-77;Keyword Unbekannt=1")]
    [TestCase("kein gültiges ===")]
    public void Wenn_die_Verbindungszeichenfolge_nicht_lesbar_ist_dann_ist_die_Datenbank_nicht_erreichbar_ohne_Zugangsdaten(string verbindung)
    {
        var fehler = Assert.ThrowsAsync<StartVerweigertException>(
            () => new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.DatenbankNichtErreichbar));
        Assert.That(fehler.Message, Does.StartWith("Datenbank nicht erreichbar: "));
        Assert.That(fehler.Message, Does.Not.Contain("Geheim-77"));
    }

    [Test]
    public void Wenn_der_SQL_Server_ein_nicht_vertrautes_Zertifikat_praesentiert_dann_nennt_die_Meldung_die_Ursache_ohne_Zugangsdaten()
    {
        var zugang = new SqlConnectionStringBuilder(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank()) { TrustServerCertificate = false };

        var fehler = Assert.ThrowsAsync<StartVerweigertException>(
            () => new MigrationenEinspielen().EinspielenAsync(zugang.ConnectionString, DateTimeOffset.Now));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.DatenbankNichtErreichbar));
        Assert.That(fehler.Message, Does.StartWith("Datenbank nicht erreichbar: ").And.Contain("Zertifikat des SQL Servers").And.Contain("LIESMICH.md"));
        Assert.That(fehler.Message, Does.Not.Contain(zugang.Password).And.Not.Contain('\n'));
    }

    [Test]
    public void Wenn_der_Datenbankzugang_falsch_ist_dann_enthaelt_die_Meldung_keinen_Zertifikathinweis()
    {
        var zugang = new SqlConnectionStringBuilder(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank()) { Password = "Falsch-77" };

        var fehler = Assert.ThrowsAsync<StartVerweigertException>(
            () => new MigrationenEinspielen().EinspielenAsync(zugang.ConnectionString, DateTimeOffset.Now));

        Assert.That(fehler.Message, Does.StartWith("Datenbank nicht erreichbar: ").And.Not.Contain("Zertifikat"));
    }
}
