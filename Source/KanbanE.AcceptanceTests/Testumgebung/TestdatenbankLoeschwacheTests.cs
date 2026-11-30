namespace KanbanE.AcceptanceTests.Testumgebung;

[TestFixture]
[Category("Akzeptanz")]
public sealed class TestdatenbankLoeschwacheTests
{
    // Namen ohne den exakten Präfix; die Demo-Datenbank selbst kommt hier nie als Ziel vor,
    // damit eine kaputte Wache sie nicht treffen kann.
    [TestCase("kanbanE_Demo_Probe")]
    [TestCase("kanbanE_Testlauf")]
    [TestCase("kanbanE_Test")]
    [TestCase("KANBANE_TEST_1a2b3c4d")]
    [TestCase(" kanbanE_Test_1a2b3c4d")]
    [TestCase("master")]
    [TestCase("")]
    public void Wenn_der_name_kein_testdatenbankname_ist_dann_loescht_die_wache_nichts(string name)
    {
        var fehler = Assert.ThrowsAsync<ArgumentException>(() => Testdatenbank.LoeschenAsync(name));

        Assert.That(fehler.ParamName, Is.EqualTo("name"));
    }
}
