using KanbanE.BL.Benutzer.Anlegen;

namespace KanbanE.BL.Tests.Benutzer.Anlegen;

[TestFixture]
public class SchluesselverletzungTests
{
    [TestCase(2627, "Violation of UNIQUE KEY constraint 'UQ_Person_Kuerzel'. Cannot insert duplicate key in object 'dbo.Person'. The duplicate key value is (jb).", Anlegeausgang.KuerzelVergeben)]
    [TestCase(2627, "Verletzung der UNIQUE KEY-Einschränkung \"UQ_Person_Kuerzel\". Ein doppelter Schlüssel kann in das dbo.Person-Objekt nicht eingefügt werden. Der doppelte Schlüsselwert ist (jb).", Anlegeausgang.KuerzelVergeben)]
    [TestCase(2627, "Violation of UNIQUE KEY constraint 'UQ_Benutzer_Anmeldename'. Cannot insert duplicate key in object 'dbo.Benutzer'. The duplicate key value is (JB).", Anlegeausgang.AnmeldenameVergeben)]
    [TestCase(2601, "Verletzung der UNIQUE KEY-Einschränkung \"UQ_Benutzer_Anmeldename\". Ein doppelter Schlüssel kann in das dbo.Benutzer-Objekt nicht eingefügt werden. Der doppelte Schlüsselwert ist (JB).", Anlegeausgang.AnmeldenameVergeben)]
    [TestCase(2627, "Violation of UNIQUE KEY constraint 'UQ_Benutzer_Anmeldename'. Cannot insert duplicate key in object 'dbo.Benutzer'. The duplicate key value is (UQ_Person_Kuerzel).", Anlegeausgang.AnmeldenameVergeben)]
    public void Wenn_der_schluessel_von_kuerzel_oder_anmeldename_verletzt_ist_dann_wird_er_in_jeder_sprache_zugeordnet(int nummer, string meldung, Anlegeausgang erwartet)
    {
        Assert.That(Schluesselverletzung.Zuordnen(nummer, meldung), Is.EqualTo(erwartet));
    }

    [TestCase(2627, "Violation of UNIQUE KEY constraint 'UQ_Benutzer_Person'. Cannot insert duplicate key in object 'dbo.Benutzer'. The duplicate key value is (7).")]
    [TestCase(2601, "Cannot insert duplicate key row in object 'dbo.Person' with unique index 'UX_Haken'. The duplicate key value is (UQ_Person_Kuerzel).")]
    [TestCase(547, "The INSERT statement conflicted with the CHECK constraint \"UQ_Person_Kuerzel\".")]
    [TestCase(2628, "String or binary data would be truncated in table 'dbo.Person', column 'Kuerzel'.")]
    public void Wenn_ein_anderer_schluessel_oder_eine_andere_fehlernummer_kommt_dann_wird_nichts_zugeordnet(int nummer, string meldung)
    {
        Assert.That(Schluesselverletzung.Zuordnen(nummer, meldung), Is.Null);
    }
}
