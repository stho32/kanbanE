using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben;

namespace KanbanE.Web.Aufgaben;

internal sealed record Aufgabenantwort(Guid Id, Nummernantwort Nummer, string Titel, string Board, Aufgabenantwort.Spaltenangabe Spalte,
    ReadOnlyCollection<string> Zustaendige, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Key = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Klasse = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Labels = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Faellig = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Herkunft = null)
{
    public static Aufgabenantwort Aus(AngelegteAufgabe aufgabe)
    {
        var zustaendige = new List<string>(aufgabe.Zustaendige.Kuerzelanzahl);
        foreach (var kuerzel in aufgabe.Zustaendige)
        {
            zustaendige.Add(kuerzel);
        }

        return new Aufgabenantwort(aufgabe.Id, Nummernantwort.Aus(aufgabe.Aufgabennummer), aufgabe.Titel, aufgabe.Board,
            new Spaltenangabe(aufgabe.SpalteId, aufgabe.Spaltenname), zustaendige.AsReadOnly(), aufgabe.Schluessel, aufgabe.Felder?.Klasse, MitInhalt(aufgabe.Felder?.Labels),
            aufgabe.Felder?.Faellig, MitInhalt(aufgabe.Felder?.Herkunft));
    }

    // Nur, was gesetzt wurde: eine leere Liste fehlt in der Antwort, damit Antworten ohne Felder byte-gleich bleiben.
    private static IReadOnlyList<string>? MitInhalt(IReadOnlyList<string>? liste)
    {
        var hatInhalt = liste is { Count: > 0 };
        if (!hatInhalt)
        {
            return null;
        }

        return liste;
    }

    public sealed record Spaltenangabe(int Id, string Name);
}
