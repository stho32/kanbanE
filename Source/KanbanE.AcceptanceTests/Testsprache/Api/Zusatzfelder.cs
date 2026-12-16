using System.Collections.Immutable;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Die feste Liste der Zusatzfelder einer Fehlerantwort (ADR-0073 Entscheidung 1, X00004): je Feld die Codes, an denen es stehen darf.
internal static class Zusatzfelder
{
    // Der Index des Eintrags (ADR-0098 Entscheidung 1) steht nur an Fehlern, die einem Eintrag gehören: den Codes des Einzelwegs und `sammel.doppelt`,
    // nie an `sammel.zu-gross`, `sammel.leer` und den Fehlern der Wurzel (`anfrage.kein-json`, `anfrage.zu-gross`, `anfrage.zu-langsam`).
    private static readonly ImmutableHashSet<string> EintragscodesDerSammelwege = ImmutableHashSet.Create("aufgabe.ungueltig", "anfrage.ungueltig", "beschreibung.ungueltig",
        "beschreibung.zu-lang", "version.ungueltig", "titel.ungueltig", "klasse.unbekannt", "labels.ungueltig", "faellig.ungueltig", "recht.fehlt", "aufgabe.nicht-gefunden",
        "aufgabe.veraltet", "sammel.doppelt",
        // Das Anlegen einer Liste (I0096, A00182): die Codes der Zeile des Einzelwegs mit dem Index der Zeile.
        "zustaendige.ungueltig", "zustaendige.unbekannt", "zustaendige.stillgelegt", "herkunft.ungueltig", "herkunft.anwendung-unbekannt", "herkunft.zu-viele");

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
        ["karten"] = code => code == "spalte.nicht-leer",
        ["eintrag"] = code => EintragscodesDerSammelwege.Contains(code)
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
