using KanbanE.BL.Migrationen;

namespace KanbanE.BL.Tests.Einspielwerk;

[TestFixture]
public class AusstehendeMigrationenBestimmenTests
{
    [Test]
    public void Wenn_das_journal_leer_ist_dann_sind_alle_migrationen_in_nummernfolge_ausstehend()
    {
        var alle = new BL.Migrationen.Migrationen(
        [
            MigrationMitNummer(3),
            MigrationMitNummer(1),
            MigrationMitNummer(2)
        ]);
        var journal = new Journalzeilen([]);

        var ausstehende = AusstehendeMigrationenBestimmen.Bestimme(alle, journal);

        Assert.That(ausstehende.Anzahl, Is.EqualTo(3));
        Assert.That(ausstehende[0].Nummer, Is.EqualTo(1));
        Assert.That(ausstehende[1].Nummer, Is.EqualTo(2));
        Assert.That(ausstehende[2].Nummer, Is.EqualTo(3));
    }

    [Test]
    public void Wenn_das_journal_einen_teil_der_migrationen_nennt_dann_bleiben_genau_die_uebrigen_ausstehend()
    {
        var alle = new BL.Migrationen.Migrationen(
        [
            MigrationMitNummer(1),
            MigrationMitNummer(2),
            MigrationMitNummer(3)
        ]);
        var journal = new Journalzeilen(
        [
            JournalzeileMitNummer(2)
        ]);

        var ausstehende = AusstehendeMigrationenBestimmen.Bestimme(alle, journal);

        Assert.That(ausstehende.Anzahl, Is.EqualTo(2));
        Assert.That(ausstehende[0].Nummer, Is.EqualTo(1));
        Assert.That(ausstehende[1].Nummer, Is.EqualTo(3));
    }

    [Test]
    public void Wenn_alle_migrationen_im_journal_stehen_dann_ist_nichts_ausstehend()
    {
        var alle = new BL.Migrationen.Migrationen(
        [
            MigrationMitNummer(1),
            MigrationMitNummer(2)
        ]);
        var journal = new Journalzeilen(
        [
            JournalzeileMitNummer(1),
            JournalzeileMitNummer(2)
        ]);

        var ausstehende = AusstehendeMigrationenBestimmen.Bestimme(alle, journal);

        Assert.That(ausstehende.Anzahl, Is.EqualTo(0));
    }

    private static Migration MigrationMitNummer(int nummer)
    {
        return new Migration(nummer, $"{nummer:0000}_test.sql", "-- Test", "ABCD");
    }

    private static Journalzeile JournalzeileMitNummer(int nummer)
    {
        return new Journalzeile(nummer, $"{nummer:0000}_test.sql", "ABCD", DateTimeOffset.UnixEpoch);
    }
}
