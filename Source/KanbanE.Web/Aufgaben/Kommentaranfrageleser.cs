using System.Text.Json;

namespace KanbanE.Web.Aufgaben;

// Liest den Körper eines Kommentars ohne Jsonanfrage.Textfeld: dort wären 5, null und „fehlt“ dasselbe (Angriffsmatrix I0105 C5).
// Hier sind „fehlt“ und null leerer Text (kommentar.leer über die Textregel), jeder andere Typ kommentar.ungueltig; ein unpaariges
// Ersatzzeichen weist schon die JSON-Tür vor diesem Leser als anfrage.ungueltig ab (ADR-0052). Nur das Feld text, genau einmal; jedes andere Feld ist keine Lesart (B8, C6) — zeitpunkt bis I0041.
internal static class Kommentaranfrageleser
{
    private const string Textfeld = "text";

    public static Gelesener Lies(byte[] koerper)
    {
        using var dokument = Jsonanfrage.LiesObjekt(koerper);
        if (dokument is null)
        {
            return Gelesener.Abgewiesen("anfrage.ungueltig");
        }

        var hatNurDasTextfeld = HatHoechstensEinmalDasTextfeld(dokument.RootElement);
        if (!hatNurDasTextfeld)
        {
            return Gelesener.Abgewiesen("anfrage.ungueltig");
        }

        var istGesendet = dokument.RootElement.TryGetProperty(Textfeld, out var text);
        if (!istGesendet)
        {
            return new Gelesener("", null);
        }

        return LiesText(text);
    }

    private static bool HatHoechstensEinmalDasTextfeld(JsonElement objekt)
    {
        var anzahl = 0;
        foreach (var feld in objekt.EnumerateObject())
        {
            var istDasTextfeld = string.Equals(LiesName(feld), Textfeld, StringComparison.Ordinal);
            if (!istDasTextfeld)
            {
                return false;
            }

            anzahl++;
        }

        return anzahl <= 1;
    }

    // Ein einzelnes Ersatzzeichen im Feldnamen lässt Name werfen; ein solcher Name ist nie das Textfeld.
    private static string? LiesName(JsonProperty feld)
    {
        try
        {
            return feld.Name;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static Gelesener LiesText(JsonElement text)
    {
        if (text.ValueKind == JsonValueKind.Null)
        {
            return new Gelesener("", null);
        }

        if (text.ValueKind != JsonValueKind.String)
        {
            return Gelesener.Abgewiesen("kommentar.ungueltig");
        }

        try
        {
            return new Gelesener(text.GetString(), null);
        }
        catch (InvalidOperationException)
        {
            return Gelesener.Abgewiesen("kommentar.ungueltig");
        }
    }

    internal sealed record Gelesener(string? Text, string? Grund)
    {
        public static Gelesener Abgewiesen(string grund) => new(null, grund);
    }
}
