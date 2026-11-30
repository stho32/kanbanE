namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class Datenbankaufraeumer
{
    internal static async Task<int> AlteResteLoeschenAsync(
        DateTime serverzeit, IReadOnlyList<TestdatenbankEintrag> datenbanken)
    {
        var alteReste = datenbanken.Where(eintrag => IstAlterFremderRest(eintrag, serverzeit)).ToArray();
        foreach (var rest in alteReste)
        {
            await Testdatenbank.LoeschenAsync(rest.Name);
        }

        return alteReste.Length;
    }

    private static bool IstAlterFremderRest(TestdatenbankEintrag eintrag, DateTime serverzeit) =>
        Datenbankreste.IstAlt(eintrag, serverzeit) && !Datenbankreste.IstVomLauf(eintrag, Testdatenbank.Laufkennung);
}
