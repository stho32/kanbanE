using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests;

[SetUpFixture]
public sealed class Datenbanklauf
{
    // stil-check: C18 Aufräumen verwaister Datenbanken ist Lauf-Infrastruktur, kein Test-Arrange.
    [OneTimeSetUp]
    public async Task VorDemErstenTestAsync()
    {
        var (serverzeit, datenbanken) = await Datenbankkatalog.LesenAsync();
        var anzahl = await Datenbankaufraeumer.AlteResteLoeschenAsync(serverzeit, datenbanken);
        TestContext.Progress.WriteLine($"Testdatenbanklauf {Testdatenbank.Laufkennung}: {anzahl} alte Reste aufgeräumt.");
    }

    // stil-check: C18 Nur am Laufende lässt sich feststellen, ob ein Test seine Datenbank zurückließ.
    [OneTimeTearDown]
    public async Task NachDemLetztenTestAsync()
    {
        try
        {
            await Datenbankaufraeumer.PruefeAufEigeneResteAsync();
        }
        catch (Exception fehler)
        {
            // NUnit3TestAdapter 5.0.0 meldet Fehler in SetUpFixture-TearDown nur als Warnung.
            using var ausgabe = new StreamWriter(Console.OpenStandardError()) { AutoFlush = true };
            ausgabe.WriteLine($"Testdatenbanklauf {Testdatenbank.Laufkennung}: {fehler.Message}");
            Environment.Exit(1);
        }
    }
}
