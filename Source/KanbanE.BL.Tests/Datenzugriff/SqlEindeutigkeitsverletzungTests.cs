using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Tests.Datenzugriff;

[TestFixture]
public sealed class SqlEindeutigkeitsverletzungTests
{
    private const string Index = "UX_ApiKey_AktiverName";

    [TestCase(2601, "Cannot insert duplicate key row in object 'dbo.ApiKey' with unique index 'UX_ApiKey_AktiverName'. The duplicate key value is (1, factory).", true)]
    [TestCase(2601, "Eine Zeile mit doppeltem Schlüssel kann in das dbo.ApiKey-Objekt mit dem eindeutigen UX_ApiKey_AktiverName-Index nicht eingefügt werden. Der doppelte Schlüsselwert ist (1, factory).", true)]
    [TestCase(2627, "Violation of UNIQUE KEY constraint 'UX_ApiKey_AktiverName'. Cannot insert duplicate key in object 'dbo.ApiKey'. The duplicate key value is (1).", true)]
    [TestCase(2627, "Verletzung der UNIQUE KEY-Einschränkung \"UX_ApiKey_AktiverName\". Ein doppelter Schlüssel kann in das dbo.ApiKey-Objekt nicht eingefügt werden. Der doppelte Schlüsselwert ist (1).", true)]
    [TestCase(2601, "Eine Zeile mit doppeltem Schlüssel kann in das dbo.ApiKey-Objekt mit dem eindeutigen UX_ApiKey_AktiverName_Alt-Index nicht eingefügt werden. Der doppelte Schlüsselwert ist (1).", false)]
    [TestCase(2601, "Eine Zeile mit doppeltem Schlüssel kann in das dbo.ApiKey-Objekt mit dem eindeutigen XUX_ApiKey_AktiverName-Index nicht eingefügt werden. Der doppelte Schlüsselwert ist (1).", false)]
    [TestCase(2601, "Eine Zeile mit doppeltem Schlüssel kann in das dbo.ApiKey-Objekt mit dem eindeutigen UX_Anderer-Index nicht eingefügt werden. Der doppelte Schlüsselwert ist (UX_ApiKey_AktiverName).", false)]
    [TestCase(2601, "Cannot insert duplicate key row in object 'dbo.ApiKey' with unique index 'UX_Anderer'. The duplicate key value is ('UX_ApiKey_AktiverName').", false)]
    [TestCase(547, "Eine Zeile mit dem eindeutigen UX_ApiKey_AktiverName-Index.", false)]
    public void Wenn_SQL_eine_Eindeutigkeit_meldet_dann_zaehlt_in_jeder_Sprache_nur_der_genannte_Name(
        int nummer, string meldung, bool erwartet)
    {
        Assert.That(SqlEindeutigkeitsverletzung.NenntSchluessel(nummer, meldung, Index), Is.EqualTo(erwartet));
    }
}
