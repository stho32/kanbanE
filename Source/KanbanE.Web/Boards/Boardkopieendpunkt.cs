using System.Collections.ObjectModel;
using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Nummernkreise;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class Boardkopieendpunkt
{
    private const string Boards = "/api/boards";
    private const int KoerpergrenzeInByte = 2048;
    private const string NichtGefunden = "board.nicht-gefunden";
    private const string RechtFehlt = "recht.fehlt";

    public static void Bilde(IEndpointRouteBuilder app, BoardDuplizieren interactor)
    {
        Func<HttpContext, string, Task<IResult>> handler = (kontext, slug) => DupliziereAsync(kontext, slug, interactor);
        app.MapPost(Boards + "/{slug}/kopien", handler).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Legt als Administrator der Vorlage eine Kopie der Board-Struktur ohne Aufgaben oder fremde Rechte an.")
            .BeschreibeKoerper<Boardendpunkt.Boardeingabe>().Produces<Kopierantwort>(201)
            .Produces<Boardendpunkt.Adresskonflikt>(409)
            .Fehler(400, "anfrage.ungueltig | board.titel-leer | board.titel-zu-lang | board.titel-ohne-adresse | board.titel-ungueltig")
            .Fehler(403, RechtFehlt).Fehler(404, NichtGefunden).Fehler(409, "board.adresse-vergeben")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> DupliziereAsync(HttpContext kontext, string slug, BoardDuplizieren interactor)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, KoerpergrenzeInByte);
        if (inhalt is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        var titel = Boardendpunkt.LiesTitel(inhalt);
        if (titel is null)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ausgang = await interactor.AusfuehrenAsync(benutzer, slug, titel, kontext.RequestAborted);
        return Beantworte(kontext, slug, ausgang);
    }

    private static IResult Beantworte(HttpContext kontext, string slug, Kopierergebnis ausgang) => ausgang switch
    {
        Kopierergebnis.Dupliziert dupliziert => AntworteMitKopie(dupliziert.Board, slug),
        Kopierergebnis.TitelAbgewiesen titel => WeiseAb(kontext, 400, Boardendpunkt.Titelfehlercode(titel.Grund)),
        Kopierergebnis.SlugVergeben konflikt => Boardendpunkt.AdresskonfliktAntwort(kontext, konflikt.Slug),
        Kopierergebnis.VorlageUnbekannt => WeiseAb(kontext, 404, NichtGefunden),
        Kopierergebnis.RechtFehlt abgewiesen => WeiseAb(kontext, 403, RechtFehlt, abgewiesen.VorlageId),
        Kopierergebnis.OhneZugang { SitzungErforderlich: true } => WeiseAb(kontext, 403, "anmeldung.sitzung-erforderlich"),
        Kopierergebnis.OhneZugang => WeiseAb(kontext, 401, "anmeldung.erforderlich"),
        _ => throw new InvalidOperationException("Der Ausgang des Board-Duplizierens ist unbekannt.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? vorlageId = null)
    {
        Log.Information("board.duplizieren-abgewiesen vorlageId={VorlageId} grund={Grund}", vorlageId, grund);
        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private static IResult AntworteMitKopie(Board board, string slug)
    {
        Log.Information("board.dupliziert boardId={BoardId}", board.Id);
        var antwort = Boardantwort.Aus(board);
        var kopie = new Kopierantwort(antwort.Slug, antwort.Titel, antwort.Spalten, antwort.Nummernkreis, antwort.Recht, slug);
        return Results.Created($"{Boards}/{board.Slug}", kopie);
    }

    private sealed record Kopierantwort(string Slug, string Titel, ReadOnlyCollection<Boardantwort.Spaltenantwort> Spalten,
        Kreisantwort Nummernkreis, string Recht, string Vorlage);
}
