using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace KanbanE.Web.Api;

// Tabelle Pfad -> Bytes der Einzelheiten, ausschließlich aus dem einmal gebauten Dokument. Der Wert einer Anfrage ist später nur der Schlüssel.
internal static class Wegeinzelheiten
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static FrozenDictionary<string, byte[]> Aus(JsonElement dokument)
    {
        var schemas = LiesSchemas(dokument);
        var tabelle = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var pfad in dokument.GetProperty("paths").EnumerateObject())
        {
            var operationen = pfad.Value.EnumerateObject().OrderBy(verb => verb.Name, StringComparer.Ordinal)
                .Select(verb => LiesOperation(verb, schemas)).ToList();
            tabelle.Add(pfad.Name, JsonSerializer.SerializeToUtf8Bytes(new Einzelheitenantwort(pfad.Name, operationen), Json));
        }

        return tabelle.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static Operationseinzelheit LiesOperation(JsonProperty verb, JsonElement schemas)
    {
        var operation = verb.Value;
        var anonym = operation.GetProperty(Wegtransformer.Anonymitaetsfeld).GetString() ?? "";
        var zugangsgrenze = operation.GetProperty(Wegtransformer.Zugangsfeld).GetString() ?? "";
        return new Operationseinzelheit(verb.Name.ToUpperInvariant(), anonym, zugangsgrenze, LiesZusammenfassung(operation),
            LiesFehler(operation), LiesKoerper(operation, schemas), LiesAbfragen(operation));
    }

    private static string LiesZusammenfassung(JsonElement operation)
    {
        var hatZusammenfassung = operation.TryGetProperty("summary", out var zusammenfassung) && zusammenfassung.ValueKind == JsonValueKind.String;
        if (!hatZusammenfassung)
        {
            return "";
        }

        return zusammenfassung.GetString() ?? "";
    }

    private static Dictionary<string, string>? LiesFehler(JsonElement operation)
    {
        var hatAntworten = operation.TryGetProperty("responses", out var antworten);
        if (!hatAntworten)
        {
            return null;
        }

        var fehler = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var antwort in antworten.EnumerateObject().Where(antwort => !antwort.Name.StartsWith('2')))
        {
            fehler.Add(antwort.Name, LiesText(antwort.Value, "description"));
        }

        var hatFehler = fehler.Count > 0;
        if (!hatFehler)
        {
            return null;
        }

        return fehler;
    }

    private static Koerperbeschreibung? LiesKoerper(JsonElement operation, JsonElement schemas)
    {
        var hatKoerper = operation.TryGetProperty("requestBody", out var koerper);
        if (!hatKoerper)
        {
            return null;
        }

        var inhalte = koerper.GetProperty("content").EnumerateObject().ToArray();
        var schema = inhalte[0].Value.GetProperty("schema");
        var istVerweis = schema.TryGetProperty("$ref", out var verweis);
        if (!istVerweis)
        {
            return new Koerperbeschreibung(null, KopiereNachJson(schema));
        }

        var name = (verweis.GetString() ?? "").Split('/').Last();
        var definition = schemas.GetProperty(name);
        return new Koerperbeschreibung(name, KopiereNachJson(definition));
    }

    private static List<Abfragebeschreibung>? LiesAbfragen(JsonElement operation)
    {
        var hatParameter = operation.TryGetProperty("parameters", out var parameter);
        if (!hatParameter)
        {
            return null;
        }

        var abfragen = parameter.EnumerateArray().Where(eintrag => LiesText(eintrag, "in") == "query")
            .Select(eintrag => new Abfragebeschreibung(LiesText(eintrag, "name"), LiesTextOderNull(eintrag, "description"))).ToList();
        var hatAbfragen = abfragen.Count > 0;
        if (!hatAbfragen)
        {
            return null;
        }

        return abfragen;
    }

    private static JsonElement LiesSchemas(JsonElement dokument) => dokument.GetProperty("components").GetProperty("schemas");

    private static JsonNode KopiereNachJson(JsonElement element) => JsonNode.Parse(element.GetRawText())!;

    private static string LiesText(JsonElement element, string feld) => LiesTextOderNull(element, feld) ?? "";

    private static string? LiesTextOderNull(JsonElement element, string feld)
    {
        var hatFeld = element.TryGetProperty(feld, out var wert) && wert.ValueKind == JsonValueKind.String;
        if (!hatFeld)
        {
            return null;
        }

        return wert.GetString();
    }
}
