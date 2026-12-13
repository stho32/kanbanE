using System.Text.Json.Serialization;
using KanbanE.BL.Boards;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class Boardendpunkt
{
    private const string Pfad = "/api/boards";

    public static void Bilde(IEndpointRouteBuilder app, BoardAnlegen boardAnlegen)
    {
        Func<HttpContext, Task<IResult>> handler = kontext => LegeAnAsync(kontext, boardAnlegen);
        app.MapPost(Pfad, handler).Wirkung(Wirkungen.Offen).AuchMitKey().Beschreibe("Legt ein Board mit eigenen Spalten und eigenem Nummernkreis an.")
            .BeschreibeKoerper<Boardeingabe>().Produces<Boardantwort>(201).Produces<Adresskonflikt>(409)
            .Fehler(400, "anfrage.ungueltig | board.titel-leer | board.titel-zu-lang | board.titel-ohne-adresse | board.titel-ungueltig")
            .Fehler(409, "board.adresse-vergeben").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, BoardAnlegen boardAnlegen)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            Log.Information("board.abgewiesen grund={Grund}", "kein-json");
            return Results.Json(Abweisung.Merke(kontext, "anfrage.kein-json"), statusCode: StatusCodes.Status415UnsupportedMediaType);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            Log.Warning("board.abgewiesen grund={Grund}", "inhalt-zu-gross");
            return Results.Json(Abweisung.Merke(kontext, "anfrage.zu-gross"), statusCode: StatusCodes.Status413PayloadTooLarge);
        }

        var titel = LiesTitel(inhalt);
        if (titel is null)
        {
            return Results.BadRequest(Abweisung.Merke(kontext, "anfrage.ungueltig"));
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await boardAnlegen.AusfuehrenAsync(benutzer, titel, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    internal static string? LiesTitel(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        return Jsonanfrage.Textfeld(dokument, "titel");
    }

    private static IResult Beantworte(HttpContext kontext, Boardanlageergebnis ergebnis) => ergebnis switch
    {
        Boardanlageergebnis.Angelegt angelegt => AntworteMitBoard(angelegt.Board),
        Boardanlageergebnis.TitelAbgewiesen abgewiesen => Results.BadRequest(Abweisung.Merke(kontext, Titelfehlercode(abgewiesen.Grund))),
        Boardanlageergebnis.SlugVergeben vergeben => AntworteMitVergebenerAdresse(kontext, vergeben),
        Boardanlageergebnis.OhneZugang => Results.Json(Abweisung.Merke(kontext, "anmeldung.erforderlich"), statusCode: StatusCodes.Status401Unauthorized),
        _ => throw new InvalidOperationException("Der Ausgang des Board-Anlegens ist unbekannt.")
    };

    private static IResult AntworteMitVergebenerAdresse(HttpContext kontext, Boardanlageergebnis.SlugVergeben vergeben) =>
        AdresskonfliktAntwort(kontext, vergeben.Slug);

    internal static IResult AdresskonfliktAntwort(HttpContext kontext, string slug)
    {
        var grund = Abweisung.Merke(kontext, "board.adresse-vergeben").Fehler;
        return Results.Conflict(new Adresskonflikt(grund, slug));
    }

    private static IResult AntworteMitBoard(Board board)
    {
        Log.Information("board.angelegt boardId={BoardId}", board.Id);
        return Results.Created($"{Pfad}/{board.Slug}", Boardantwort.Aus(board));
    }

    internal static string Titelfehlercode(Titelgrund grund) => grund switch
    {
        Titelgrund.Leer => "board.titel-leer",
        Titelgrund.ZuLang => "board.titel-zu-lang",
        Titelgrund.OhneAdresse => "board.titel-ohne-adresse",
        Titelgrund.Ungueltig => "board.titel-ungueltig",
        _ => throw new ArgumentOutOfRangeException(nameof(grund), grund, "Unbekannter Grund für einen ungültigen Board-Titel.")
    };

    internal sealed record Boardeingabe([property: JsonRequired] string Titel);

    internal sealed record Adresskonflikt([property: JsonRequired] string Fehler, [property: JsonRequired] string Slug);
}
