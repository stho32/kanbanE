using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Ereignisse.Nachtragen;

// Der Wunsch, eine Aufgabe oder Bewegung zu einem früheren Zeitpunkt in die Historie zu schreiben (ADR-0074).
// Eine Lesart für das Feld `zeitpunkt`: genau dieser Name, höchstens einmal, RFC 3339 in festen Formen mit Versatz.
// `JsonElement.TryGetProperty` nähme bei doppeltem Schlüssel den letzten; darum zählt der Leser die Eigenschaften selbst.
public sealed partial record Nachtragswunsch(DateTimeOffset Zeitpunkt)
{
    public const string Feldname = Jsonkoerper.Nachtragsfeld;

    private static readonly string[] Formen = ["yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mm:ssK"];

    public static Nachtragslesung Lies(JsonElement koerper)
    {
        var namensgleiche = new List<JsonProperty>();
        foreach (var eigenschaft in koerper.EnumerateObject())
        {
            var heisstWieDasFeld = string.Equals(eigenschaft.Name, Feldname, StringComparison.OrdinalIgnoreCase);
            if (heisstWieDasFeld)
            {
                namensgleiche.Add(eigenschaft);
            }
        }

        var kommtNichtVor = namensgleiche.Count == 0;
        if (kommtNichtVor)
        {
            return new Nachtragslesung.KeinWunsch();
        }

        var kommtGenauEinmalMitDemRichtigenNamenVor = namensgleiche.Count == 1 && namensgleiche[0].Name == Feldname;
        if (!kommtGenauEinmalMitDemRichtigenNamenVor)
        {
            return new Nachtragslesung.Ungueltig();
        }

        return LiesWert(namensgleiche[0].Value);
    }

    private static Nachtragslesung LiesWert(JsonElement wert)
    {
        var istLeer = wert.ValueKind == JsonValueKind.Null;
        if (istLeer)
        {
            return new Nachtragslesung.KeinWunsch();
        }

        var istText = wert.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return new Nachtragslesung.Ungueltig();
        }

        var text = wert.GetString()!;
        var hatFesteForm = FesteForm().IsMatch(text);
        var istZeitpunkt = DateTimeOffset.TryParseExact(text, Formen, CultureInfo.InvariantCulture, DateTimeStyles.None, out var zeitpunkt);
        if (!hatFesteForm || !istZeitpunkt)
        {
            return new Nachtragslesung.Ungueltig();
        }

        return new Nachtragslesung.Gelesen(new Nachtragswunsch(zeitpunkt.ToUniversalTime()));
    }

    // Nur ASCII-Ziffern, genau ein `T`, `Z` groß oder Versatz mit Doppelpunkt; \z statt $, damit kein Zeilenende folgt.
    [GeneratedRegex(@"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,7})?(Z|[+-][0-9]{2}:[0-9]{2})\z", RegexOptions.CultureInvariant)]
    private static partial Regex FesteForm();
}
