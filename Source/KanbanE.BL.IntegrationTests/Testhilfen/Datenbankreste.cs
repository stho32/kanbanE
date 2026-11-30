namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal sealed record TestdatenbankEintrag(string Name, DateTime AngelegtAm);

internal static class Datenbankreste
{
    private static readonly TimeSpan Schonfrist = TimeSpan.FromHours(6);

    internal static bool IstAlt(TestdatenbankEintrag eintrag, DateTime serverzeit) =>
        eintrag.Name.StartsWith(Testdatenbank.Praefix, StringComparison.Ordinal) &&
        serverzeit - eintrag.AngelegtAm > Schonfrist;

    internal static bool IstVomLauf(TestdatenbankEintrag eintrag, string laufkennung) =>
        eintrag.Name.StartsWith($"{Testdatenbank.Praefix}{laufkennung}_", StringComparison.Ordinal);
}
