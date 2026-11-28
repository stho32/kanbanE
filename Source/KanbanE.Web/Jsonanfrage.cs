using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;

namespace KanbanE.Web;

internal static class Jsonanfrage
{
    private const string Json = "application/json";
    private const string Utf8 = "utf-8";
    private const int HoechstgroesseInByte = 16 * 1024;

    public static bool IstJson(string? inhaltstyp)
    {
        var istLesbar = MediaTypeHeaderValue.TryParse(inhaltstyp, out var typ);
        if (!istLesbar || typ is null)
        {
            return false;
        }

        var istJsonTyp = string.Equals(typ.MediaType.Value, Json, StringComparison.OrdinalIgnoreCase);
        var zeichensatz = typ.Charset.Value?.Trim('"');
        var istUtf8OderOhneZeichensatz = zeichensatz is null || string.Equals(zeichensatz, Utf8, StringComparison.OrdinalIgnoreCase);
        return istJsonTyp && istUtf8OderOhneZeichensatz;
    }

    public static async Task<byte[]?> LiesBegrenztAsync(HttpRequest anfrage, CancellationToken ct)
    {
        var istZuGross = BegrenzeInhalt(anfrage);
        if (istZuGross)
        {
            return null;
        }

        try
        {
            using var puffer = new MemoryStream();
            await anfrage.Body.CopyToAsync(puffer, ct);
            return puffer.ToArray();
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return null;
        }
    }

    public static JsonDocument? LiesObjekt(byte[] inhalt)
    {
        try
        {
            var dokument = JsonDocument.Parse(inhalt);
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

    public static string? Textfeld(JsonDocument dokument, string name)
    {
        var hatFeldAlsText = dokument.RootElement.TryGetProperty(name, out var feld) && feld.ValueKind == JsonValueKind.String;
        if (!hatFeldAlsText)
        {
            return null;
        }

        try
        {
            return feld.GetString();
        }
        catch (InvalidOperationException)
        {
            // Ein einzelnes Surrogat ("\ud83d") ist kein gültiger Text.
            return null;
        }
    }

    private static bool BegrenzeInhalt(HttpRequest anfrage)
    {
        var grenze = anfrage.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (grenze is { IsReadOnly: false })
        {
            grenze.MaxRequestBodySize = HoechstgroesseInByte;
        }

        return anfrage.ContentLength > HoechstgroesseInByte;
    }
}
