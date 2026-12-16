using KanbanE.BL.Aufgaben.Verlauf;

namespace KanbanE.Web.Aufgaben;

// Die Antwort des Verlaufs (A00180): je Eintrag die Grundfelder und die Felder seiner Art flach nebeneinander, genau in der Reihenfolge der Positivliste; `weiter` ist der Cursor der nächsten Seite oder null.
internal sealed record Aufgabenverlaufsantwort(IReadOnlyList<IReadOnlyDictionary<string, object?>> Eintraege, long Anzahl, string? Weiter)
{
    public static Aufgabenverlaufsantwort Aus(Verlaufsseite seite) =>
        new(seite.Eintraege.Select(Eintrag).ToList(), seite.Anzahl, seite.Weiter?.AlsText());

    private static IReadOnlyDictionary<string, object?> Eintrag(Aufgabenverlaufseintrag eintrag)
    {
        var felder = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["art"] = eintrag.Art,
            ["zeitpunkt"] = eintrag.Zeitpunkt,
            ["nachgetragen"] = eintrag.GeschriebenAm is DateTimeOffset geschrieben ? new Nachtrag(geschrieben) : null,
            ["wer"] = eintrag.Wer,
            ["ueber"] = eintrag.Ueber is Verlaufsperson ueber ? new Eigentuemer(ueber.Kuerzel, ueber.Name) : null
        };
        foreach (var feld in eintrag.Felder)
        {
            felder[feld.Key] = feld.Value;
        }

        return felder;
    }

    private sealed record Nachtrag(DateTimeOffset GeschriebenAm);

    private sealed record Eigentuemer(string Kuerzel, string Name);
}
