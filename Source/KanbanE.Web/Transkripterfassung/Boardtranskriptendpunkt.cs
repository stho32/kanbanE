using KanbanE.BL.Transkripterfassung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Transkripterfassung;

// Dünner Adapter (A00106, ADR-0059): der geltende Wert eines Boards für jeden mit Leserecht am Board, auch mit Key. Ein Board ohne Leserecht und ein
// unbekanntes Board antworten gleich (404), ohne zu verraten, dass es das Board gibt. Schreibwege je Board kommen mit I0082 an dieselbe Adresse.
internal sealed class Boardtranskriptendpunkt(BoardTranskriptLesen lesen)
{
    internal const string Pfad = "/api/boards/{slug}/transkripte";

    public void Bilde(IEndpointRouteBuilder app) =>
        app.MapGet(Pfad, (Func<HttpContext, string, Task<IResult>>)LiesAsync).AuchMitKey()
            .Beschreibe("Nennt für ein lesbares Board, ob Transkripte erfasst werden (erfassen) und woher der Wert kommt (quelle: vorgabe oder board): " +
                "der eigene Wert des Boards, sonst die Vorgabe der Instanz. Ein Board ohne Leserecht und ein unbekanntes Board antworten gleich.")
            .Produces<Boardtranskriptantwort>().Fehler(404, "board.nicht-gefunden");

    private async Task<IResult> LiesAsync(HttpContext kontext, string slug)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var wert = await lesen.LiesAsync(benutzer, slug, kontext.RequestAborted);
        if (wert is null)
        {
            return Results.Json(Abweisung.Merke(kontext, "board.nicht-gefunden"), statusCode: StatusCodes.Status404NotFound);
        }

        kontext.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new Boardtranskriptantwort(wert.Erfasst, Quellname(wert.Quelle)));
    }

    private static string Quellname(Transkriptquelle quelle) => quelle switch
    {
        Transkriptquelle.Board => "board",
        Transkriptquelle.Vorgabe => "vorgabe",
        _ => throw new ArgumentOutOfRangeException(nameof(quelle), quelle, null)
    };
}

internal sealed record Boardtranskriptantwort(bool Erfassen, string Quelle);
