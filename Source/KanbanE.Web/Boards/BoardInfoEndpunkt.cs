using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using KanbanE.BL.Boards.Info;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class BoardInfoEndpunkt
{
    public const string Route = "/api/boards/{slug}/info";
    private const int HoechstgroesseInByte = 128 * 1024;

    public static void Bilde(IEndpointRouteBuilder app, BoardInfoLesen lesen, BoardInfoSetzen setzen)
    {
        app.MapGet(Route, (HttpContext kontext, string slug) => LiesAsync(kontext, slug, lesen))
            .Beschreibe("Liest den Info-Text eines sichtbaren Boards mit seiner Version.")
            .Produces<Infostand>().Fehler(404, "board.nicht-gefunden");
        app.MapPut(Route, (HttpContext kontext, string slug) => SetzeAsync(kontext, slug, setzen))
            .Beschreibe("Setzt den Info-Text eines bearbeitbaren Boards. Ein unveränderter Text behält seinen bisherigen Stand.")
            .BeschreibeKoerper<Infoeingabe>().Produces<Infostand>()
            .Fehler(400, "anfrage.ungueltig | info.text-ungueltig | info.text-zu-lang | info.version-ungueltig")
            .Fehler(403, "recht.fehlt").Fehler(404, "board.nicht-gefunden").Fehler(408, "anfrage.zu-langsam")
            .Fehler(409, "info.veraltet").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json")
            .Fehler(503, "info.zu-schnell");
    }

    public static IResult BoardNichtGefunden(HttpContext kontext) => WeiseAb(kontext, 404, "board.nicht-gefunden");

    private static async Task<IResult> LiesAsync(HttpContext kontext, string slug, BoardInfoLesen lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var stand = await lesen.LiesAsync(benutzer, slug, kontext.RequestAborted);
        if (stand is null)
        {
            return BoardNichtGefunden(kontext);
        }

        return Results.Ok(stand);
    }

    private static async Task<IResult> SetzeAsync(HttpContext kontext, string slug, BoardInfoSetzen setzen)
    {
        var anfrage = kontext.Request;
        var istJson = Jsonanfrage.IstJson(anfrage.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json");
        }

        byte[]? bytes;
        try
        {
            bytes = await Jsonanfrage.LiesBegrenztAsync(anfrage, kontext.RequestAborted, HoechstgroesseInByte);
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == 400)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status408RequestTimeout)
        {
            // Mindestrate des Transports unterschritten: der Rumpf kommt nicht mehr an, der Takt bleibt unberührt.
            return WeiseAb(kontext, 408, "anfrage.zu-langsam");
        }

        if (bytes is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        if (!Utf8.IsValid(bytes))
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        using var dokument = Jsonanfrage.LiesObjekt(bytes);
        if (dokument is null)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        (string? text, JsonElement? version) rohwerte;
        try
        {
            rohwerte = LiesRohwerte(dokument);
        }
        catch (InvalidOperationException)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await setzen.SetzeAsync(benutzer, slug, rohwerte.text, rohwerte.version, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static (string? Text, JsonElement? Version) LiesRohwerte(JsonDocument dokument)
    {
        var text = Jsonanfrage.Textfeld(dokument, "text");
        var hatVersion = dokument.RootElement.TryGetProperty("version", out var feld);
        if (hatVersion)
        {
            return (text, feld);
        }

        return (text, null);
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Infosetzergebnis ergebnis) => ergebnis switch
    {
        Infosetzergebnis.Gesetzt gesetzt => AntworteMitGeaendertemStand(benutzerId, gesetzt),
        Infosetzergebnis.Unveraendert unveraendert => Results.Ok(unveraendert.Stand),
        Infosetzergebnis.InfoformUngueltig ungueltig => WeiseAb(kontext, 400, ungueltig.Grund),
        Infosetzergebnis.InfoBoardNichtSichtbar => BoardNichtGefunden(kontext),
        Infosetzergebnis.InfoSchreibenNichtErlaubt verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.BoardId),
        Infosetzergebnis.ZuSchnell zuSchnell => WeiseAb(kontext, 503, "info.zu-schnell", zuSchnell.BoardId),
        Infosetzergebnis.Veraltet veraltet => WeiseAb(kontext, 409, "info.veraltet", veraltet.BoardId),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Setzen des Info-Texts.")
    };

    private static IResult AntworteMitGeaendertemStand(int benutzerId, Infosetzergebnis.Gesetzt gesetzt)
    {
        Log.Information("board.info-gesetzt boardId={BoardId} benutzerId={BenutzerId} laenge={Laenge} version={Version}",
            gesetzt.BoardId, benutzerId, gesetzt.Laenge, gesetzt.Stand.Version);
        return Results.Ok(gesetzt.Stand);
    }

    // Die Board-Id steht nur in der Zeile, wenn der Benutzer das Board sehen darf; der Slug nie (er entsteht aus dem Titel).
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        if (boardId is int id)
        {
            Log.Information("board.info-abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.info-abgewiesen grund={Grund}", grund);
        }

        if (status == 503)
        {
            kontext.Response.Headers.RetryAfter = "1";
        }

        if ((status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1")
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Infoeingabe([property: JsonRequired] string Text, int? Version = null);
}
