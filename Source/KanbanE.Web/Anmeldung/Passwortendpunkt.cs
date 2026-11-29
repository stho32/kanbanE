using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.Web.Protokoll;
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
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, benutzer.Anmeldename, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, benutzer.Anmeldename, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        var eingabe = LiesPasswoerter(inhalt);
        if (eingabe is null)
        {
            return Abweisen(kontext, benutzer.Anmeldename, StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var ergebnis = await aenderung.AendernAsync(benutzer.Id, benutzer.IdHash, eingabe.Bisheriges, eingabe.Neues, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis, benutzer.Anmeldename);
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

    private static IResult Beantworte(HttpContext kontext, Passwortaenderungsergebnis ergebnis, string anmeldename)
    {
        switch (ergebnis.Ausgang)
        {
            case Passwortaenderungsausgang.Geaendert:
                Log.Information("passwort.geaendert benutzer={Benutzer} beendeteSitzungen={BeendeteSitzungen}", anmeldename, ergebnis.BeendeteSitzungen);
                return Results.NoContent();
            case Passwortaenderungsausgang.ZuKurz:
                return Abweisen(kontext, anmeldename, StatusCodes.Status400BadRequest, "passwort.zu-kurz");
            case Passwortaenderungsausgang.ZuLang:
                return Abweisen(kontext, anmeldename, StatusCodes.Status400BadRequest, "passwort.zu-lang");
            case Passwortaenderungsausgang.BisherigesFalsch:
                ProtokolliereBegonneneSperre(ergebnis.Begonnen);
                return Abweisen(kontext, anmeldename, StatusCodes.Status400BadRequest, "passwort.bisheriges-falsch");
            case Passwortaenderungsausgang.Gesperrt:
                return BeantworteGesperrt(kontext, anmeldename, ergebnis.Wartezeit!.Value);
            case Passwortaenderungsausgang.Ueberlastet:
                Log.Warning("passwort.aenderung-abgewiesen benutzer={Benutzer} grund={Grund}", anmeldename, "passwort.ueberlastet");
                return Bremsantwort.Ueberlastet(kontext.Response, "passwort.ueberlastet");
            default:
                throw new InvalidOperationException("Unbekannter Ausgang der Passwortänderung.");
        }
    }

    private static IResult BeantworteGesperrt(HttpContext kontext, string anmeldename, TimeSpan rest)
    {
        Log.Warning("passwort.aenderung-abgewiesen benutzer={Benutzer} grund={Grund}", anmeldename, "passwort.warten");
        return Bremsantwort.Warten(kontext.Response, rest, "passwort.warten");
    }

    private static void ProtokolliereBegonneneSperre(BegonneneWartezeit? begonnen)
    {
        if (begonnen is null)
        {
            return;
        }

        Log.Information("passwort.gesperrt fehlversuche={Fehlversuche} wartezeitSekunden={WartezeitSekunden}",
            begonnen.Fehlversuche, Wartezeit.GanzeSekunden(begonnen.Wartezeit));
    }

    // Ein falsches bisheriges Passwort und fremde Anfragen sind ein möglicher Hinweis auf Missbrauch (Warning);
    // eine zu kurze oder zu lange Eingabe ist ein Vertippen (Information).
    private static IResult Abweisen(HttpContext kontext, string anmeldename, int status, string grund)
    {
        var istVertippen = grund is "passwort.zu-kurz" or "passwort.zu-lang";
        if (istVertippen)
        {
            Log.Information("passwort.aenderung-abgewiesen benutzer={Benutzer} grund={Grund}", anmeldename, grund);
        }
        else
        {
            Log.Warning("passwort.aenderung-abgewiesen benutzer={Benutzer} grund={Grund}", anmeldename, grund);
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed class Passworteingabe(string bisheriges, string neues)
    {
        public string Bisheriges { get; } = bisheriges;
        public string Neues { get; } = neues;
    }
}
