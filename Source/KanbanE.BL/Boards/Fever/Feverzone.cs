using System.Text.Json;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Fever;

// Eine Zone (Gelb oder Rot): zwei ganze Grenzen von 0 bis 1000 Prozent Pufferverbrauch — „von“ bei 0 % Fortschritt, „bis“ bei 100 % Fortschritt (wie kanbanD). Innerhalb einer Zone
// gibt es keine Ordnung; ob Gelb an beiden Enden nicht über Rot liegt, prüft erst die Mischung am wirksamen Stand.
public readonly record struct Feverzone(int Von, int Bis)
{
    public const int Kleinste = 0;
    public const int Groesste = 1000;

    // null heißt: keine zulässige Zone — kein Objekt, ein Feld zu wenig oder zu viel, eine Grenze ohne ganze Zahl in der Spanne.
    public static Feverzone? Pruefe(JsonElement wert)
    {
        var istObjekt = wert.ValueKind == JsonValueKind.Object;
        if (!istObjekt)
        {
            return null;
        }

        var felder = wert.EnumerateObject().ToList();
        var hatGenauVonUndBis = felder.Count == 2 && felder.Select(feld => feld.Name).Order(StringComparer.Ordinal).SequenceEqual(["bis", "von"]);
        if (!hatGenauVonUndBis)
        {
            return null;
        }

        var von = LiesGrenze(wert.GetProperty("von"));
        var bis = LiesGrenze(wert.GetProperty("bis"));
        if (von is null || bis is null)
        {
            return null;
        }

        return new Feverzone(von.Value, bis.Value);
    }

    private static int? LiesGrenze(JsonElement wert)
    {
        var istZahl = wert.ValueKind == JsonValueKind.Number;
        if (!istZahl)
        {
            return null;
        }

        // Nur die Schreibweise ganzer Zahlen: „1.0“, „1e2“ und „-0“ sind andere Texte als „1“.
        var grenze = Ziffernspanne.Lies(Abfragewert.Aus([wert.GetRawText()]), vorgabe: 0, kleinste: Kleinste, groesste: Groesste);
        if (grenze is null)
        {
            return null;
        }

        return (int)grenze.Value;
    }
}
