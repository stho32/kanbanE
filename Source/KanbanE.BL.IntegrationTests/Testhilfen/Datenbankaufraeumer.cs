namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class Datenbankaufraeumer
{
    internal static async Task<int> AlteResteLoeschenAsync(
        DateTime serverzeit, IReadOnlyList<TestdatenbankEintrag> datenbanken)
    {
        var alteReste = datenbanken.Where(eintrag => IstAlterFremderRest(eintrag, serverzeit)).ToArray();
        await LoescheResteAsync(alteReste);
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
        await LoescheResteAsync(eigeneReste);
        throw new InvalidOperationException($"Eigene Testdatenbanken nach Testende aufgeräumt: {namen}");
    }

    private static async Task LoescheResteAsync(IReadOnlyList<TestdatenbankEintrag> reste)
    {
        foreach (var rest in reste)
        {
            await Testdatenbank.LoeschenAsync(rest.Name);
        }
    }

    private static bool IstAlterFremderRest(TestdatenbankEintrag eintrag, DateTime serverzeit) =>
        Datenbankreste.IstAlt(eintrag, serverzeit) && !IstEigenerRest(eintrag);

    private static bool IstEigenerRest(TestdatenbankEintrag eintrag) =>
        Datenbankreste.IstVomLauf(eintrag, Testdatenbank.Laufkennung);
}
