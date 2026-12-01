using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class NotwegTreiber
{
    public static async Task<Befehlsausgang> FahreAsync(Testkonfiguration konfiguration, byte[] eingabe,
        string[] argumente, IReadOnlyDictionary<string, string>? umgebung = null)
    {
        await using var befehl = Programmprozess.Starte(konfiguration, umgebung, argumente, mitStandardeingabe: true);
        await befehl.SchreibeStandardeingabeAsync(eingabe);
        var exitcode = await befehl.WarteAufEndeAsync();
        return new Befehlsausgang(exitcode, befehl.Ausgabe(), befehl.Fehlerausgabe());
    }

    internal sealed record Befehlsausgang(int Exitcode, IReadOnlyList<string> Ausgabe, IReadOnlyList<string> Fehlerausgabe);
}
