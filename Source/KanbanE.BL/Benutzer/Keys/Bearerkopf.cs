namespace KanbanE.BL.Benutzer.Keys;

public static class Bearerkopf
{
    private const string Schema = "Bearer ";

    // Nur genau ein Authorization-Wert zählt; bei mehreren Zeilen wäre der Wert, der gilt, nicht eindeutig.
    public static string? SchluesselAus(IReadOnlyList<string?> werte)
    {
        var hatEinzelnenBearerwert = werte.Count == 1 && werte[0]?.StartsWith(Schema, StringComparison.OrdinalIgnoreCase) == true;
        if (!hatEinzelnenBearerwert)
        {
            return null;
        }

        return werte[0]![Schema.Length..];
    }
}
