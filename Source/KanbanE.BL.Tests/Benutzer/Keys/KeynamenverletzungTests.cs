using KanbanE.BL.Benutzer.Keys;

namespace KanbanE.BL.Tests.Benutzer.Keys;

[TestFixture]
public sealed class KeynamenverletzungTests
{
    [TestCase(2601, "Cannot insert duplicate key row in object 'dbo.ApiKey' with unique index 'UX_ApiKey_AktiverName'. The duplicate key value is (1, factory).", true)]
    [TestCase(2601, "Eine Zeile mit doppeltem Schlüssel kann in das dbo.ApiKey-Objekt mit dem eindeutigen UX_ApiKey_AktiverName-Index nicht eingefügt werden. Der doppelte Schlüsselwert ist (1, factory).", true)]
    [TestCase(2627, "Verletzung der UNIQUE KEY-Einschränkung \"UX_ApiKey_AktiverName\". Der doppelte Schlüsselwert ist (1).", true)]
    [TestCase(2601, "Eine Zeile ... mit dem eindeutigen UQ_ApiKey_SchluesselHash-Index nicht eingefügt werden. Der doppelte Schlüsselwert ist (UX_ApiKey_AktiverName).", false)]
    [TestCase(2628, "String or binary data would be truncated in table 'dbo.ApiKey', column 'Name'.", false)]
    public void Wenn_SQL_eine_Eindeutigkeit_meldet_dann_zaehlt_nur_der_aktive_Keyname(int nummer, string meldung, bool erwartet)
    {
        Assert.That(Keynamenverletzung.LiegtVor(nummer, meldung), Is.EqualTo(erwartet));
    }
}
