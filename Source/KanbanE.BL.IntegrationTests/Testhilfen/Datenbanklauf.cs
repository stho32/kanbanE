using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests;

[SetUpFixture]
public sealed class Datenbanklauf
{
    // stil-check: C18 Nur am Laufende lässt sich feststellen, ob ein Test seine Datenbank zurückließ.
    [OneTimeTearDown]
    public async Task NachDemLetztenTestAsync()
    {
        // Ein Lauf ohne Testdatenbank (etwa auf einem Rechner ohne SQL Server) braucht den Server nicht.
        var hatDatenbankenAngelegt = Datenbankaufraeumer.HatDatenbankenAngelegt;
        if (!hatDatenbankenAngelegt)
        {
            return;
        }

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
