using System.Text.Json;
using KanbanE.BL.Fremdtext;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;

namespace KanbanE.Web;

internal static class Jsonanfrage
{
    private const string Json = "application/json";
    private const string Utf8 = "utf-8";
    private const int HoechstgroesseInByte = 16 * 1024;
    private const int TransportrahmenInByte = 112 * 1024;
    private const int WachstumsblockInByte = 64 * 1024;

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

    public static async Task<byte[]?> LiesBegrenztAsync(HttpRequest anfrage, CancellationToken ct,
        int hoechstgroesseInByte = HoechstgroesseInByte)
    {
        var istZuGross = BegrenzeInhalt(anfrage, hoechstgroesseInByte);
        if (istZuGross)
        {
            return null;
        }

        return await MitUebersetzungAsync(anfrage, () => LiesInEinenPufferAsync(anfrage, hoechstgroesseInByte, ct));
    }

    // Für große Höchstgrößen (Sammelwege, Angriffsmatrix I0036 F5): der Puffer wächst mit den gelesenen Bytes, nie mit der Angabe des Clients — ein Aufruf, der 8 MiB verspricht
    // und nichts sendet, hält nur den ersten Block. Die Mindestrate (HTTP/1.x) der Anfrage setzt der Weg vorher (Aufgabensammelendpunkt); wo es sie nicht gibt (HTTP/2), nennt er
    // die Gesamtfrist des Lesens, deren Ablauf wie eine unterschrittene Mindestrate übersetzt wird.
    public static async Task<byte[]?> LiesWachsendAsync(HttpRequest anfrage, CancellationToken ct, int hoechstgroesseInByte, TimeSpan? gesamtfrist = null)
    {
        var istZuGross = BegrenzeInhalt(anfrage, hoechstgroesseInByte);
        if (istZuGross)
        {
            return null;
        }

        using var frist = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (gesamtfrist is { } dauer)
        {
            frist.CancelAfter(dauer);
        }

        try
        {
            return await MitUebersetzungAsync(anfrage, () => LiesWachsendInnenAsync(anfrage, hoechstgroesseInByte, frist.Token));
        }
        catch (OperationCanceledException fehler) when (frist.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw Uebersetze(anfrage, Lesefehlerart.ZuLangsam, fehler);
        }
    }

    private static async Task<byte[]?> LiesInEinenPufferAsync(HttpRequest anfrage, int hoechstgroesseInByte, CancellationToken ct)
    {
        var puffergroesse = hoechstgroesseInByte + 1;
        if (anfrage.ContentLength is long inhaltslaenge)
        {
            puffergroesse = (int)inhaltslaenge;
        }

        var puffer = new byte[puffergroesse];
        var gelesen = await anfrage.Body.ReadAtLeastAsync(puffer, puffer.Length, throwOnEndOfStream: false, ct);
        var enthaeltZuVieleNutzbytes = gelesen > hoechstgroesseInByte;
        if (enthaeltZuVieleNutzbytes)
        {
            return null;
        }

        if (gelesen == puffer.Length)
        {
            return puffer;
        }

        return puffer[..gelesen];
    }

    private static async Task<byte[]?> LiesWachsendInnenAsync(HttpRequest anfrage, int hoechstgroesseInByte, CancellationToken ct)
    {
        var puffer = new byte[Math.Min(WachstumsblockInByte, hoechstgroesseInByte + 1)];
        var gelesen = 0;
        while (true)
        {
            var istVoll = gelesen == puffer.Length;
            if (istVoll)
            {
                Array.Resize(ref puffer, (int)Math.Min((long)puffer.Length * 2, hoechstgroesseInByte + 1L));
            }

            var neu = await anfrage.Body.ReadAsync(puffer.AsMemory(gelesen), ct);
            if (neu == 0)
            {
                break;
            }

            gelesen += neu;
            var enthaeltZuVieleNutzbytes = gelesen > hoechstgroesseInByte;
            if (enthaeltZuVieleNutzbytes)
            {
                return null;
            }
        }

        return puffer[..gelesen];
    }

    private static async Task<byte[]?> MitUebersetzungAsync(HttpRequest anfrage, Func<Task<byte[]?>> lies)
    {
        try
        {
            return await lies();
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return null;
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status408RequestTimeout)
        {
            // Mindestrate des Transports unterschritten: die Fehlerkette antwortet 408, bevor eine Fachlogik schreibt.
            throw Uebersetze(anfrage, Lesefehlerart.ZuLangsam, fehler);
        }
        catch (BadHttpRequestException fehler)
        {
            // Kaputter Rahmen (Chunk-Länge, Daten länger als angekündigt) oder ein Körper, der vor seinem Ende abgeschlossen wird.
            throw Uebersetze(anfrage, Lesefehlerart.Ungueltig, fehler);
        }
        catch (IOException fehler)
        {
            // Zurückgesetzt oder abgebrochen: der Client ist weg. Sonst ist der Rahmen kaputt, etwa eine überlaufende Chunk-Länge.
            var hatAufgegeben = fehler is ConnectionResetException || anfrage.HttpContext.RequestAborted.IsCancellationRequested;
            var art = Lesefehlerart.Ungueltig;
            if (hatAufgegeben)
            {
                art = Lesefehlerart.Abbruch;
            }

            throw Uebersetze(anfrage, art, fehler);
        }
    }

    // Nach einem Lesefehler liegt der Rest des Körpers noch auf der Leitung: die Antwort schließt die Verbindung (HTTP/1.1).
    private static Koerperlesefehler Uebersetze(HttpRequest anfrage, Lesefehlerart art, Exception ursache)
    {
        var istEinsPunktEins = anfrage.Protocol == "HTTP/1.1";
        if (istEinsPunktEins && !anfrage.HttpContext.Response.HasStarted)
        {
            anfrage.HttpContext.Response.Headers.Connection = "close";
        }

        return new Koerperlesefehler(art, ursache);
    }

    // Die einzige JSON-Tür der Wege (ADR-0052): null heißt 400 anfrage.ungueltig, auch bei ungültigem Unicode an irgendeiner Stelle.
    public static JsonDocument? LiesObjekt(byte[] inhalt) => Jsonkoerper.LiesObjekt(inhalt);

    // Nur Anlegen und Bewegen (ADR-0074): die Tür lässt das Feld `zeitpunkt` durch, ihr Leser urteilt darüber.
    public static JsonDocument? LiesObjektMitNachtrag(byte[] inhalt) => Jsonkoerper.LiesObjektMitNachtrag(inhalt);

    // Für Leser mit eigenem Utf8JsonReader: vor der Übergabe rufen.
    public static bool IstTextgueltig(ReadOnlySpan<byte> inhalt) => Jsonkoerper.IstTextgueltig(inhalt);

    public static string? Textfeld(JsonDocument dokument, string name)
    {
        var hatFeldAlsText = dokument.RootElement.TryGetProperty(name, out var feld) && feld.ValueKind == JsonValueKind.String;
        if (!hatFeldAlsText)
        {
            return null;
        }

        // Hinter der Tür (LiesObjekt) ist jede Zeichenkette gültiges Unicode: GetString wirft nicht mehr.
        return feld.GetString();
    }

    private static bool BegrenzeInhalt(HttpRequest anfrage, int hoechstgroesseInByte)
    {
        var grenze = anfrage.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (grenze is { IsReadOnly: false })
        {
            grenze.MaxRequestBodySize = hoechstgroesseInByte;
            if (anfrage.ContentLength is null)
            {
                // Kestrel zählt bei chunked auch den Transportrahmen; die Nutzdaten begrenzen wir beim Lesen.
                grenze.MaxRequestBodySize = hoechstgroesseInByte + TransportrahmenInByte;
            }
        }

        return anfrage.ContentLength > hoechstgroesseInByte;
    }
}
