using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Loeschung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class Loeschendpunkt
{
    private const string Boardweg = "/api/boards/{slug}";
    private const string NichtGefunden = "board.nicht-gefunden";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string OhneAnmeldung = "anmeldung.erforderlich";
    private const string Verboten = KeinRecht + " | " + SitzungErforderlich;

    public static void Bilde(IEndpointRouteBuilder app, BoardLoeschen loeschen, LoeschfolgenLesen folgen)
    {
        app.MapDelete(Boardweg, (HttpContext kontext, string slug) => LoescheAsync(kontext, slug, loeschen)).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Löscht ein verwaltetes Board, ohne Aufgaben oder Nummern zu entfernen. Der Weg liest keinen Körper.")
            .Produces<Loeschantwort>().Fehler(StatusCodes.Status401Unauthorized, OhneAnmeldung)
            .Fehler(StatusCodes.Status403Forbidden, Verboten).Fehler(StatusCodes.Status404NotFound, NichtGefunden);
        app.MapGet(Boardweg + "/loeschfolgen", (HttpContext kontext, string slug) => LiesFolgenAsync(kontext, slug, folgen)).Wirkung(Wirkungen.BoardLesenAlsAdministrator)
            .Beschreibe("Liest die Zahl der Karten und der Aufgaben, die nach dem Löschen auf keinem Board liegen würden.")
            .Produces<Loeschfolgen>().Fehler(StatusCodes.Status401Unauthorized, OhneAnmeldung)
            .Fehler(StatusCodes.Status403Forbidden, Verboten).Fehler(StatusCodes.Status404NotFound, NichtGefunden);
    }

    private static async Task<IResult> LoescheAsync(HttpContext kontext, string slug, BoardLoeschen loeschen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await loeschen.AusfuehrenAsync(benutzer, slug, kontext.RequestAborted);
        if (ergebnis is Boardloeschergebnis.Geloescht board)
        {
            Log.Information("board.geloescht boardId={BoardId} karten={Karten} nurHier={NurHier}",
                board.BoardId, board.Folgen.Karten, board.Folgen.NurHier);
            return Results.Ok(new Loeschantwort(board.Slug, board.Titel, board.Folgen.Karten, board.Folgen.NurHier));
        }

        return WeiseAb(kontext, ergebnis);
    }

    private static async Task<IResult> LiesFolgenAsync(HttpContext kontext, string slug, LoeschfolgenLesen folgen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await folgen.AusfuehrenAsync(benutzer, slug, kontext.RequestAborted);
        if (ergebnis is Boardloeschergebnis.FolgenGelesen gelesen)
        {
            return Results.Ok(gelesen.Folgen);
        }

        return WeiseAb(kontext, ergebnis);
    }

    private static IResult WeiseAb(HttpContext kontext, Boardloeschergebnis ergebnis)
    {
        var (status, grund) = ergebnis switch
        {
            Boardloeschergebnis.BoardUnbekannt => (StatusCodes.Status404NotFound, NichtGefunden),
            Boardloeschergebnis.KeinRecht => (StatusCodes.Status403Forbidden, KeinRecht),
            Boardloeschergebnis.SitzungErforderlich => (StatusCodes.Status403Forbidden, SitzungErforderlich),
            Boardloeschergebnis.SitzungUngueltig => (StatusCodes.Status401Unauthorized, OhneAnmeldung),
            _ => throw new InvalidOperationException("Der Ausgang der Boardlöschung ist unbekannt.")
        };
        Log.Information("board.loeschen-abgewiesen grund={Grund}", grund);
        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Loeschantwort(string Slug, string Titel, int Karten, int NurHier);
}
