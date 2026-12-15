using System.Text.Json;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Spaltennamen der Anfrage; `Nach` fehlt oder ist JSON-null, wenn die Folgespalte gemeint ist (Angriffsmatrix D9, E6).
public sealed record Ziehanfrage(string Von, string? Nach)
{
    private const int HoechstensCodepunkte = 200;

    // Die Form des Körpers (Angriffsmatrix D7, D9, E7): `von` ist ein nichtleerer Text, `nach` fehlt, ist null oder ein ebensolcher Text; beide höchstens 200 Codepunkte.
    // Andere Felder werden nicht gelesen. Null heißt 400 spalte.ungueltig; die Wurzel ist hinter der JSON-Tür ein Objekt.
    public static Ziehanfrage? Lies(JsonElement wurzel)
    {
        var hatVon = wurzel.TryGetProperty("von", out var vonFeld) && IstBrauchbar(vonFeld);
        if (!hatVon)
        {
            return null;
        }

        var hatNach = wurzel.TryGetProperty("nach", out var nachFeld) && nachFeld.ValueKind != JsonValueKind.Null;
        if (!hatNach)
        {
            return new Ziehanfrage(vonFeld.GetString()!, null);
        }

        var istNachBrauchbar = IstBrauchbar(nachFeld);
        if (!istNachBrauchbar)
        {
            return null;
        }

        return new Ziehanfrage(vonFeld.GetString()!, nachFeld.GetString());
    }

    private static bool IstBrauchbar(JsonElement feld)
    {
        if (feld.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var text = feld.GetString()!;
        var istLeer = string.IsNullOrWhiteSpace(text);
        return !istLeer && text.EnumerateRunes().Count() <= HoechstensCodepunkte;
    }
}
