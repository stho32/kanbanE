using KanbanE.BL.Migrationen;

namespace KanbanE.BL.Tests.Migrationen;

[TestFixture]
[Category("I0002")]
public class TransaktionssteuerungTests
{
    [TestCase("COMMIT;", "COMMIT")]
    [TestCase("rollback work;", "ROLLBACK")]
    [TestCase("BEGIN /* Grund */ trAn;", "BEGIN TRAN")]
    [TestCase("BEGIN -- Kommentar\r\nTRANSACTION;", "BEGIN TRAN")]
    [TestCase("begin distributed transaction;", "BEGIN DISTRIBUTED TRAN")]
    [TestCase("save tran Sicherung;", "SAVE TRAN")]
    [TestCase("IF 1 = 1 BEGIN\nCOMMIT; END;", "COMMIT")]
    [TestCase("/* vor /* innen */ noch außen */ ROLLBACK;", "ROLLBACK")]
    public void Wenn_SQL_die_Transaktion_steuert_dann_wird_der_Befehl_erkannt(string sql, string befehl)
    {
        Assert.That(Transaktionssteuerung.Finde(sql), Is.EqualTo(befehl));
    }

    [TestCase("-- COMMIT\nSELECT CommitDatum FROM dbo.A;")]
    [TestCase("/* vor /* innen */ ROLLBACK */ SELECT 1;")]
    [TestCase("SELECT N'Zitat '' COMMIT', [ROLLBACK], \"COMMIT\", @COMMIT, #Rollback;")]
    [TestCase("BEGIN TRY SELECT 1; END TRY BEGIN CATCH SELECT 2; END CATCH;")]
    public void Wenn_SQL_nur_ueber_Transaktionen_spricht_dann_wird_es_nicht_abgelehnt(string sql)
    {
        Assert.That(Transaktionssteuerung.Finde(sql), Is.Null);
    }
}
