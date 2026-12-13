using System.Collections.Immutable;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Die feste Liste der Zusatzfelder einer Fehlerantwort (ADR-0073 Entscheidung 1, X00004): je Feld die Codes, an denen es stehen darf.
internal static class Zusatzfelder
{
    private static readonly ImmutableDictionary<string, Func<string, bool>> ErlaubtJeFeld = new Dictionary<string, Func<string, bool>>
    {
        ["wartezeitSekunden"] = code => code.EndsWith(".warten", StringComparison.Ordinal),
        ["slug"] = code => code == "board.adresse-vergeben",
        ["anwendungen"] = code => code == "remote.verwendet",
        ["aufgaben"] = code => code == "anwendung.verwendet",
        ["boards"] = code => code == "anwendung.gebunden",
        ["archiviert"] = code => code == "anwendung.gebunden",
        ["kuerzel"] = code => code == "zustaendige.stillgelegt",
        ["meldung"] = code => code == "remote.basis-zugangsdaten",
        ["karten"] = code => code == "spalte.nicht-leer"
    }.ToImmutableDictionary();

    public static IReadOnlyList<string> Namen => [.. ErlaubtJeFeld.Keys];

    public static string? Verstoss(string code, string feld)
    {
        var istBekannt = ErlaubtJeFeld.TryGetValue(feld, out var darfAnCode);
        if (!istBekannt)
        {
            return $"Feld {feld} steht nicht in der Liste der Zusatzfelder";
        }

        var istAnIhremCode = darfAnCode!(code);
        if (!istAnIhremCode)
        {
            return $"Feld {feld} steht an {code}, nicht an seinem Code";
        }

        return null;
    }
}
