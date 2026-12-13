using System.Text.Json;

namespace KanbanE.BL.Transkripterfassung;

// Die Wahl „Transkripte erfassen“ eines Boards aus dem Körper (R00135, ADR-0087 Entscheidung 1): genau ein Feld `erfassen` mit dem JSON-Wert true oder false. Alles andere —
// Text, Zahl, null, ein fehlendes, zweites oder doppeltes Feld, ein anderes Objekt — ist `WertUngueltig`. null und das leere Objekt setzen nie zurück; zurück auf die Vorgabe gibt es
// nur als eigene Handlung ohne Körper. Das Wort für den Verlauf („an“, „aus“, „vorgabe“) steht an genau dieser Stelle.
public abstract record Transkriptwahl
{
    private Transkriptwahl() { }

    public sealed record An(bool Erfassen) : Transkriptwahl;
    public sealed record WertUngueltig : Transkriptwahl;

    public static Transkriptwahl Lies(JsonElement koerper)
    {
        var istObjekt = koerper.ValueKind == JsonValueKind.Object;
        if (!istObjekt)
        {
            return new WertUngueltig();
        }

        var eigenschaften = koerper.EnumerateObject().ToList();
        var istGenauEinFeld = eigenschaften.Count == 1 && string.Equals(eigenschaften[0].Name, "erfassen", StringComparison.Ordinal);
        if (!istGenauEinFeld)
        {
            return new WertUngueltig();
        }

        return eigenschaften[0].Value.ValueKind switch
        {
            JsonValueKind.True => new An(true),
            JsonValueKind.False => new An(false),
            _ => new WertUngueltig()
        };
    }

    // Der Wert eines Boards im Verlauf und im Protokoll: ohne eigenen Wert „vorgabe“.
    public static string Wort(bool? boardwert) => boardwert switch
    {
        true => "an",
        false => "aus",
        null => "vorgabe"
    };
}
