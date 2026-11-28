using KanbanE.BL.Benutzer.Aendern;
using Serilog;

namespace KanbanE.Web.Anmeldung;

internal static class Passwortendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app, Passwortaenderung aenderung)
    {
        Func<HttpContext, Task<IResult>> route = kontext => AendereAsync(kontext, aenderung);
        app.MapPut("/api/wer/passwort", route);
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, Passwortaenderung aenderung)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        var eingabe = LiesPasswoerter(inhalt);
        if (eingabe is null)
        {
            return Abweisen(StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aenderung.AendernAsync(benutzer.BenutzerId, benutzer.IdHash, eingabe.Bisheriges, eingabe.Neues, kontext.RequestAborted);
        return Beantworte(ergebnis, benutzer.Anmeldename);
    }

    private static Passworteingabe? LiesPasswoerter(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var bisheriges = Jsonanfrage.Textfeld(dokument, "bisheriges");
        var neues = Jsonanfrage.Textfeld(dokument, "neues");
        if (bisheriges is null || neues is null)
        {
            return null;
        }

        return new Passworteingabe(bisheriges, neues);
    }

    private static IResult Beantworte(Passwortaenderungsergebnis ergebnis, string anmeldename)
    {
        switch (ergebnis.Ausgang)
        {
            case Passwortaenderungsausgang.Geaendert:
                Log.Information("passwort.geaendert benutzer={Benutzer} beendeteSitzungen={BeendeteSitzungen}", anmeldename, ergebnis.BeendeteSitzungen);
                return Results.NoContent();
            case Passwortaenderungsausgang.ZuKurz:
                return Abweisen(StatusCodes.Status400BadRequest, "passwort.zu-kurz");
            case Passwortaenderungsausgang.ZuLang:
                return Abweisen(StatusCodes.Status400BadRequest, "passwort.zu-lang");
            case Passwortaenderungsausgang.BisherigesFalsch:
                return Abweisen(StatusCodes.Status400BadRequest, "passwort.bisheriges-falsch");
            default:
                throw new InvalidOperationException("Unbekannter Ausgang der Passwortänderung.");
        }
    }

    private static IResult Abweisen(int status, string grund)
    {
        Log.Information("passwort.aenderung-abgewiesen grund={Grund}", grund);
        return Results.Json(new Fehlerantwort(grund), statusCode: status);
    }

    private sealed class Passworteingabe(string bisheriges, string neues)
    {
        public string Bisheriges { get; } = bisheriges;
        public string Neues { get; } = neues;
    }
}
