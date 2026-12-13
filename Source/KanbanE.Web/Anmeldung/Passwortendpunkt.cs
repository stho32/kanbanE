using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Anmeldung;

internal static class Passwortendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app, Passwortaenderung aenderung)
    {
        Func<HttpContext, Task<IResult>> route = kontext => AendereAsync(kontext, aenderung);
        app.MapPut("/api/wer/passwort", route).Wirkung(Wirkungen.Eigen).AuchBeiPasswortpflicht()
            .Beschreibe("Ändert das eigene Passwort und beendet andere Sitzungen des Benutzers.")
            .BeschreibeKoerper<Passworteingabe>().Produces(204)
            .Fehler(400, "anfrage.ungueltig | passwort.zu-kurz | passwort.zu-lang | passwort.bisheriges-falsch | passwort.unveraendert")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json")
            .Fehler(429, "passwort.warten").Fehler(503, "passwort.ueberlastet");
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, Passwortaenderung aenderung)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, benutzer.Id, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, benutzer.Id, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        var eingabe = LiesPasswoerter(inhalt);
        if (eingabe is null)
        {
            return Abweisen(kontext, benutzer.Id, StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var ergebnis = await aenderung.AendernAsync(benutzer.Id, benutzer.IdHash, benutzer.MussPasswortAendern, eingabe.Bisheriges, eingabe.Neues,
            kontext.RequestAborted);
        return Beantworte(kontext, ergebnis, benutzer);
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

    private static IResult Beantworte(HttpContext kontext, Passwortaenderungsergebnis ergebnis, AngemeldeterBenutzer benutzer)
    {
        switch (ergebnis.Ausgang)
        {
            case Passwortaenderungsausgang.Geaendert:
                Log.Information("passwort.geaendert benutzer={Benutzer} beendeteSitzungen={BeendeteSitzungen} pflicht={Pflicht}",
                    benutzer.Anmeldename, ergebnis.BeendeteSitzungen, Pflichttext(benutzer));
                return Results.NoContent();
            case Passwortaenderungsausgang.ZuKurz:
                return Abweisen(kontext, benutzer.Id, StatusCodes.Status400BadRequest, "passwort.zu-kurz");
            case Passwortaenderungsausgang.ZuLang:
                return Abweisen(kontext, benutzer.Id, StatusCodes.Status400BadRequest, "passwort.zu-lang");
            case Passwortaenderungsausgang.Unveraendert:
                return Abweisen(kontext, benutzer.Id, StatusCodes.Status400BadRequest, "passwort.unveraendert");
            case Passwortaenderungsausgang.BisherigesFalsch:
                ProtokolliereBegonneneSperre(ergebnis.Begonnen);
                return Abweisen(kontext, benutzer.Id, StatusCodes.Status400BadRequest, "passwort.bisheriges-falsch");
            case Passwortaenderungsausgang.Gesperrt:
                return BeantworteGesperrt(kontext, benutzer.Id, ergebnis.Wartezeit!.Value);
            case Passwortaenderungsausgang.Ueberlastet:
                Log.Warning("passwort.aenderung-abgewiesen benutzerId={BenutzerId} grund={Grund}", benutzer.Id, "passwort.ueberlastet");
                return Bremsantwort.Ueberlastet(kontext.Response, "passwort.ueberlastet");
            default:
                throw new InvalidOperationException("Unbekannter Ausgang der Passwortänderung.");
        }
    }

    private static string Pflichttext(AngemeldeterBenutzer benutzer)
    {
        if (benutzer.MussPasswortAendern)
        {
            return "ja";
        }

        return "nein";
    }

    private static IResult BeantworteGesperrt(HttpContext kontext, int benutzerId, TimeSpan rest)
    {
        Log.Warning("passwort.aenderung-abgewiesen benutzerId={BenutzerId} grund={Grund}", benutzerId, "passwort.warten");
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

    // Der Anmeldename steht nie in einer Abweisung (Leitplanke 11, R00011): nur die Benutzer-ID als Bezug.
    // Ein falsches bisheriges Passwort und fremde Anfragen sind ein möglicher Hinweis auf Missbrauch (Warning);
    // eine zu kurze oder zu lange Eingabe ist ein Vertippen (Information).
    private static IResult Abweisen(HttpContext kontext, int benutzerId, int status, string grund)
    {
        var istVertippen = grund is "passwort.zu-kurz" or "passwort.zu-lang" or "passwort.unveraendert";
        if (istVertippen)
        {
            Log.Information("passwort.aenderung-abgewiesen benutzerId={BenutzerId} grund={Grund}", benutzerId, grund);
        }
        else
        {
            Log.Warning("passwort.aenderung-abgewiesen benutzerId={BenutzerId} grund={Grund}", benutzerId, grund);
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Passworteingabe([property: JsonRequired] string Bisheriges, [property: JsonRequired] string Neues);
}
