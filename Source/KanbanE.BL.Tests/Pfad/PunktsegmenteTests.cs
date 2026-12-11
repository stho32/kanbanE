namespace KanbanE.BL.Tests.Pfad;

// R00118 K2 (ADR-0079 Abschnitt 2): die Regel als reine Funktion auf dem Rohziel; ein Zeichen Unterschied ist je ein Fall.
[TestFixture]
public sealed class PunktsegmenteTests
{
    [TestCase("/.")]
    [TestCase("/..")]
    [TestCase("/%2e")]
    [TestCase("/%2E")]
    [TestCase("/%2e%2e")]
    [TestCase("/%2E%2E")]
    [TestCase("/.%2e")]
    [TestCase("/%2e.")]
    [TestCase("/.%2E")]
    [TestCase("/%2E.")]
    [TestCase("/%2E%2e")]
    [TestCase("/%2e%2E")]
    [TestCase("/api/boards/e/spalten/%2e%2e")]
    [TestCase("/api/boards/e/spalten/..")]
    [TestCase("/api/boards/e/spalten/.%2E/")]
    [TestCase("/%2e%2e/%2E%2E/api/x")]
    [TestCase("/x/%2e%2e/api/boards/entwicklung")]
    [TestCase("/api/./boards/./e/spalten/%2e%2e/.")]
    [TestCase("/api/boards/e/spalten/%2e%2e?x=1")]
    [TestCase("/api/boards/e/spalten/..?")]
    [TestCase("/api/x/%2E%2E?%2e%2e")]
    [TestCase("http://localhost:46000/api/%2e%2e/x")]
    [TestCase("/a/%2e%2e/%0d")]
    public void Wenn_ein_segment_nach_einmaligem_dekodieren_punkt_oder_zwei_punkte_ist_dann_ist_es_ein_treffer(string rohziel)
    {
        var istTreffer = KanbanE.BL.Pfad.Punktsegmente.EnthaeltEines(rohziel);

        Assert.That(istTreffer, Is.True, rohziel);
    }

    [TestCase("")]
    [TestCase("*")]
    [TestCase("/")]
    [TestCase("//")]
    [TestCase("///")]
    [TestCase("/api//boards")]
    [TestCase("/api/boards//")]
    [TestCase("/...")]
    [TestCase("/....")]
    [TestCase("/%2e%2e%2e")]
    [TestCase("/..;")]
    [TestCase("/..;/x")]
    [TestCase("/%2e%2e;x")]
    [TestCase("/%252e%252e")]
    [TestCase("/%252e")]
    [TestCase("/%2e%2e%2f")]
    [TestCase("/%2e%2e%2F")]
    [TestCase("/a%2f%2e%2e%2fb")]
    [TestCase("/..%2f..")]
    [TestCase("/\\..\\x")]
    [TestCase("/..\\")]
    [TestCase("/%5c..%5c")]
    [TestCase("/%2%65%2e")]
    [TestCase("/.%2")]
    [TestCase("/%2e%")]
    [TestCase("/%2e%2")]
    [TestCase("/%2e%2e%20")]
    [TestCase("/%2e%2e%09")]
    [TestCase("/%2e%2e%0a")]
    [TestCase("/%20..")]
    [TestCase("/.a")]
    [TestCase("/a..")]
    [TestCase("/a.b")]
    [TestCase("/a.")]
    [TestCase("/..a")]
    [TestCase("/%2ea")]
    [TestCase("/%EF%BC%8E%EF%BC%8E")]
    [TestCase("/%C0%AE%C0%AE")]
    [TestCase("/%u002e%u002e")]
    [TestCase("/..#f")]
    [TestCase("/..%23f")]
    [TestCase("/..%3f")]
    [TestCase("/%2e%2e%3F")]
    [TestCase("/api/boards/e?y=..")]
    [TestCase("/api/boards/e?%2e%2e")]
    [TestCase("/api/boards/e?x=%2e%2e/y")]
    [TestCase("/api/boards/e?y=/../")]
    [TestCase("/?..")]
    [TestCase("/x?/../")]
    [TestCase("/x#..")]
    public void Wenn_kein_segment_genau_punkt_oder_zwei_punkte_ist_dann_ist_es_kein_treffer(string rohziel)
    {
        var istTreffer = KanbanE.BL.Pfad.Punktsegmente.EnthaeltEines(rohziel);

        Assert.That(istTreffer, Is.False, rohziel);
    }
}
