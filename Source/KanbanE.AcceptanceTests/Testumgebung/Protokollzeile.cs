using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed class Protokollzeile
{
    private readonly JsonElement _felder;

    private Protokollzeile(string roh, JsonElement felder)
    {
        Roh = roh;
        _felder = felder;
    }

    public string Roh { get; }

    public string Ereignis => Text("ereignis") ?? "";

    public string Stufe => Text("stufe") ?? "";

    public string Zeit => Text("zeit") ?? "";

    public string Anfrage => Text("anfrage") ?? "";

    public static Protokollzeile? Lies(string text)
    {
        var siehtAusWieJson = text.StartsWith('{') && text.EndsWith('}');
        if (!siehtAusWieJson)
        {
            return null;
        }

        try
        {
            using var dokument = JsonDocument.Parse(text);
            var istObjekt = dokument.RootElement.ValueKind == JsonValueKind.Object;
            if (!istObjekt)
            {
                return null;
            }

            return new Protokollzeile(text, dokument.RootElement.Clone());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public bool Hat(string feld)
    {
        return _felder.TryGetProperty(feld, out _);
    }

    public string? Text(string feld)
    {
        var hatFeld = _felder.TryGetProperty(feld, out var wert);
        if (!hatFeld)
        {
            return null;
        }

        return wert.ValueKind switch
        {
            JsonValueKind.String => wert.GetString(),
            JsonValueKind.Null => null,
            _ => wert.GetRawText()
        };
    }

    public int? Zahl(string feld)
    {
        var hatFeld = _felder.TryGetProperty(feld, out var wert);
        var istZahl = hatFeld && wert.ValueKind == JsonValueKind.Number;
        if (!istZahl)
        {
            return null;
        }

        return wert.GetInt32();
    }

    public override string ToString()
    {
        return Roh;
    }
}
