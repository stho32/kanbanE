using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class NotwegTreiber
{
    public static async Task<Befehlsausgang> FahreAsync(Testkonfiguration konfiguration, byte[]? eingabe,
        string[] argumente, IReadOnlyDictionary<string, string>? umgebung = null)
    {
        await using var befehl = Programmprozess.Starte(konfiguration, umgebung, argumente, mitStandardeingabe: true);
        if (eingabe is not null)
        {
            await befehl.SchreibeStandardeingabeAsync(eingabe);
        }
        var exitcode = await befehl.WarteAufEndeAsync();
        return new Befehlsausgang(exitcode, befehl.Ausgabe(), befehl.Fehlerausgabe());
    }

    public static async Task<Notwegzustand> LiesZustandAsync(string verbindung)
    {
        var hash = await Datenbankleser.PasswortHashDesSuperadminsAsync(verbindung);
        var sitzungen = await Datenbankleser.AnzahlSitzungenAsync(verbindung);
        var historie = await LiesHistorieAsync(verbindung);
        return new Notwegzustand(hash, sitzungen, historie.Count);
    }

    public static Task<List<string>> LiesHistorieAsync(string verbindung) =>
        new SqlZugriff().MitVerbindungAsync(verbindung, offen => offen.LiesAsync("""
            SELECT CONCAT(Art, '|', AlterWert, '|', NeuerWert)
              FROM dbo.BenutzerEreignis
             ORDER BY Nr;
            """, [], leser => leser.GetString(0), default));

    public static Task EntferneHistorientabelleAsync(string verbindung) =>
        new SqlZugriff().MitVerbindungAsync(verbindung, offen => offen.FuehreAusAsync(
            "DROP TABLE dbo.BenutzerEreignis;", [], default));

    internal sealed record Befehlsausgang(int Exitcode, IReadOnlyList<string> Ausgabe, IReadOnlyList<string> Fehlerausgabe);

    internal sealed record Notwegzustand(string Hash, int Sitzungen, int Historienzeilen);
}
