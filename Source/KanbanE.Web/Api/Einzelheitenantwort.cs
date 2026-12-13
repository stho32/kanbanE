using System.Text.Json;
using System.Text.Json.Serialization;

namespace KanbanE.Web.Api;

// R00134: die Einzelheiten eines Pfads, eine Scheibe des einmal gebauten OpenAPI-Dokuments. Ein Feld ohne Inhalt fehlt (nie null, nie leer).
internal sealed record Einzelheitenantwort(string Pfad, IReadOnlyList<Operationseinzelheit> Operationen);

internal sealed record Operationseinzelheit(
    string Methode,
    string Anonym,
    string Zugangsgrenze,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Wirkung,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Mindeststufe,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Nachtragsstufe,
    string Zusammenfassung,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, string>? Fehler,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Koerperbeschreibung? Koerper,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<Abfragebeschreibung>? Abfragen);

// Schemaname und die Definition aus components/schemas; tiefere Verweise darin bleiben Verweise auf das Dokument.
internal sealed record Koerperbeschreibung(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Schema,
    JsonElement Definition);

internal sealed record Abfragebeschreibung(
    string Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text);
