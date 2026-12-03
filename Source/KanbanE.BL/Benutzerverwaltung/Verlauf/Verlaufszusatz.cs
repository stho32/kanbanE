using System.Text.Json;

namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

// Aus dem gespeicherten Wert eines Ereignisses zeigt der Verlauf nur Zahlen (etwa die Zahl beendeter Sitzungen):
// Texte wie ein Kürzel, ein Name oder gar ein Hash erscheinen nie (R00036).
public sealed class Verlaufszusatz
{
    private readonly KeyValuePair<string, long>[] _zahlen;

    private Verlaufszusatz(IEnumerable<KeyValuePair<string, long>> zahlen)
    {
        _zahlen = zahlen.ToArray();
    }

    public static Verlaufszusatz Keiner { get; } = new([]);

    public int Zahlenanzahl => _zahlen.Length;

    public static Verlaufszusatz NurZahlenAus(string? neuerWert)
    {
        using var dokument = LiesObjekt(neuerWert);
        if (dokument is null)
        {
            return new Verlaufszusatz([]);
        }

        return new Verlaufszusatz(GanzeZahlenAus(dokument.RootElement));
    }

    private static JsonDocument? LiesObjekt(string? neuerWert)
    {
        if (string.IsNullOrEmpty(neuerWert))
        {
            return null;
        }

        try
        {
            var dokument = JsonDocument.Parse(neuerWert);
            var istObjekt = dokument.RootElement.ValueKind == JsonValueKind.Object;
            if (!istObjekt)
            {
                dokument.Dispose();
                return null;
            }

            return dokument;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static List<KeyValuePair<string, long>> GanzeZahlenAus(JsonElement objekt)
    {
        var zahlen = new List<KeyValuePair<string, long>>();
        foreach (var feld in objekt.EnumerateObject())
        {
            var istGanzeZahl = feld.Value.ValueKind == JsonValueKind.Number && feld.Value.TryGetInt64(out _);
            if (istGanzeZahl)
            {
                zahlen.Add(new KeyValuePair<string, long>(feld.Name, feld.Value.GetInt64()));
            }
        }

        return zahlen;
    }

    public IEnumerator<KeyValuePair<string, long>> GetEnumerator() => ((IEnumerable<KeyValuePair<string, long>>)_zahlen).GetEnumerator();
}
