using KanbanE.BL.Migrationen;
using KanbanE.BL.Start;

namespace KanbanE.BL.Tests.Migrationen;

[TestFixture]
[Category("I0002")]
public class MigrationenVorpruefenTests
{
    [Test]
    public void Wenn_die_Pruefsumme_einer_eingespielten_Migration_vom_Journal_abweicht_dann_wird_der_Start_verweigert()
    {
        var alle = new BL.Migrationen.Migrationen([Migration(1, "-- a", "ABCD"), Migration(2, "-- b", "1234")]);
        var journal = new Journalzeilen([Journalzeile(1, "ABCD"), Journalzeile(2, "FFFF")]);

        var fehler = Assert.Throws<StartVerweigertException>(() => MigrationenVorpruefen.Pruefe(alle, journal, new AusstehendeMigrationen([])));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Migration));
        Assert.That(fehler.Message, Is.EqualTo("Migration 0002_test.sql verändert: Prüfsumme weicht vom Journal ab."));
    }

    [Test]
    public void Wenn_die_Pruefsummen_nur_in_der_Schreibweise_abweichen_dann_gelten_sie_als_gleich()
    {
        var alle = new BL.Migrationen.Migrationen([Migration(1, "-- a", "abcd")]);
        var journal = new Journalzeilen([Journalzeile(1, "ABCD")]);

        Assert.DoesNotThrow(() => MigrationenVorpruefen.Pruefe(alle, journal, new AusstehendeMigrationen([])));
    }

    [Test]
    public void Wenn_eine_ausstehende_Migration_Transaktionssteuerung_enthaelt_dann_wird_sie_abgelehnt()
    {
        var offen = Migration(2, "CREATE TABLE dbo.A (Id INT);\nBEGIN TRANSACTION;", "1234");
        var alle = new BL.Migrationen.Migrationen([Migration(1, "-- a", "ABCD"), offen]);
        var journal = new Journalzeilen([Journalzeile(1, "ABCD")]);

        var fehler = Assert.Throws<StartVerweigertException>(() => MigrationenVorpruefen.Pruefe(alle, journal, new AusstehendeMigrationen([offen])));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Migration));
        Assert.That(fehler.Message, Does.StartWith("Migration 0002_test.sql abgelehnt: enthält Transaktionssteuerung ("));
    }

    [Test]
    public void Wenn_eine_eingespielte_Migration_Transaktionssteuerung_enthaelt_dann_wird_sie_nicht_mehr_beanstandet()
    {
        var eingespielt = Migration(1, "BEGIN TRANSACTION;", "ABCD");
        var alle = new BL.Migrationen.Migrationen([eingespielt]);
        var journal = new Journalzeilen([Journalzeile(1, "ABCD")]);

        Assert.DoesNotThrow(() => MigrationenVorpruefen.Pruefe(alle, journal, new AusstehendeMigrationen([])));
    }

    [Test]
    public void Wenn_Pruefsummen_und_Migrationen_sauber_sind_dann_wirft_die_Vorpruefung_nicht()
    {
        var offen = Migration(2, "CREATE TABLE dbo.A (Id INT);", "1234");
        var alle = new BL.Migrationen.Migrationen([Migration(1, "-- a", "ABCD"), offen]);
        var journal = new Journalzeilen([Journalzeile(1, "ABCD")]);

        Assert.DoesNotThrow(() => MigrationenVorpruefen.Pruefe(alle, journal, new AusstehendeMigrationen([offen])));
    }

    private static Migration Migration(int nummer, string sql, string pruefsumme)
    {
        return new Migration(nummer, $"{nummer:0000}_test.sql", sql, pruefsumme);
    }

    private static Journalzeile Journalzeile(int nummer, string pruefsumme)
    {
        return new Journalzeile(nummer, $"{nummer:0000}_test.sql", pruefsumme, DateTimeOffset.UnixEpoch);
    }
}
