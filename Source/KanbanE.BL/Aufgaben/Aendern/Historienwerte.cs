using System.Globalization;
using System.Text.Json;

namespace KanbanE.BL.Aufgaben.Aendern;

// Werte der Historienzeilen der Felder (R00045 K1): die Klasse nur als {"klasseId": n}, keine Labels als [], leer als null.
internal static class Historienwerte
{
    private static readonly JsonSerializerOptions LabelJson = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string? Klasse(int? klasseId)
    {
        if (klasseId is not int id)
        {
            return null;
        }

        return JsonSerializer.Serialize(new { klasseId = id });
    }

    public static string Labels(Labelliste labels)
    {
        var texte = new List<string>(labels.Labelanzahl);
        foreach (var label in labels)
        {
            texte.Add(label.Text);
        }

        return JsonSerializer.Serialize(texte, LabelJson);
    }

    public static string? Faelligkeit(DateOnly? tag)
    {
        if (tag is not DateOnly wert)
        {
            return null;
        }

        return wert.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

}
