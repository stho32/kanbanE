using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class Datenbankaufraeumer
{
    private const int MaximaleVersuche = 5;
    private const int WartezeitInMillisekunden = 200;
    private static readonly TimeSpan Wartezeit = TimeSpan.FromMilliseconds(WartezeitInMillisekunden);

    // Der erste Aufruf räumt alte Reste ab; Tests ohne Datenbank brauchen weder den Server noch den Zugang.
    private static readonly Lazy<Task> ErsterLauf = new(AlteResteDiesesLaufsAbraeumenAsync);

    internal static bool HatDatenbankenAngelegt => ErsterLauf.IsValueCreated;

    internal static Task VorDerErstenDatenbankAsync() => ErsterLauf.Value;

    internal static async Task<int> AlteResteLoeschenAsync(
        DateTime serverzeit, IReadOnlyList<TestdatenbankEintrag> datenbanken)
    {
        var alteReste = datenbanken.Where(eintrag => IstAlterFremderRest(eintrag, serverzeit)).ToArray();
        await LoescheResteAsync(alteReste, Testdatenbank.LoeschenAsync, StehtImKatalogAsync, Wartezeit);
        return alteReste.Length;
    }

    internal static async Task PruefeAufEigeneResteAsync()
    {
        var (_, datenbanken) = await Datenbankkatalog.LesenAsync();
        var eigeneReste = datenbanken.Where(IstEigenerRest).ToArray();
        if (eigeneReste.Length == 0)
        {
            return;
        }

        var namen = string.Join(", ", eigeneReste.Select(eintrag => eintrag.Name));
        await LoescheResteAsync(eigeneReste, Testdatenbank.LoeschenAsync, StehtImKatalogAsync, Wartezeit);
        throw new InvalidOperationException($"Eigene Testdatenbanken nach Testende aufgeräumt: {namen}");
    }

    internal static async Task LoescheResteAsync(
        IReadOnlyList<TestdatenbankEintrag> reste,
        Func<string, Task> loeschen,
        Func<string, Task<bool>> stehtImKatalog,
        TimeSpan wartezeit)
    {
        foreach (var rest in reste)
        {
            await LoescheRestAsync(rest.Name, loeschen, stehtImKatalog, wartezeit);
        }
    }

    private static async Task AlteResteDiesesLaufsAbraeumenAsync()
    {
        var (serverzeit, datenbanken) = await Datenbankkatalog.LesenAsync();
        var anzahl = await AlteResteLoeschenAsync(serverzeit, datenbanken);
        TestContext.Progress.WriteLine($"Testdatenbanklauf {Testdatenbank.Laufkennung}: {anzahl} alte Reste aufgeräumt.");
    }

    private static async Task LoescheRestAsync(
        string name, Func<string, Task> loeschen, Func<string, Task<bool>> stehtImKatalog, TimeSpan wartezeit)
    {
        for (var versuch = 1; versuch <= MaximaleVersuche; versuch++)
        {
            try
            {
                await loeschen(name);
                return;
            }
            catch (SqlException) when (versuch < MaximaleVersuche)
            {
                // Ein gleichzeitiger Aufräumer löscht denselben Rest gerade; das Ergebnis zählt, nicht der Fehler.
            }

            await Task.Delay(wartezeit);
            var istSchonWeg = !await stehtImKatalog(name);
            if (istSchonWeg)
            {
                return;
            }
        }
    }

    internal static async Task<bool> StehtImKatalogAsync(string name)
    {
        var (_, datenbanken) = await Datenbankkatalog.LesenAsync();
        return datenbanken.Any(eintrag => eintrag.Name == name);
    }

    private static bool IstAlterFremderRest(TestdatenbankEintrag eintrag, DateTime serverzeit) =>
        Datenbankreste.IstAlt(eintrag, serverzeit) && !IstEigenerRest(eintrag);

    private static bool IstEigenerRest(TestdatenbankEintrag eintrag) =>
        Datenbankreste.IstVomLauf(eintrag, Testdatenbank.Laufkennung);
}
