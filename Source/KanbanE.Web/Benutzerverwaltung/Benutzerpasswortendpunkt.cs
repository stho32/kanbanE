using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzerverwaltung.Passwortsetzen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed class Benutzerpasswortendpunkt(PasswortSetzen passwortSetzen)
{
    public const string Pfad = "/api/benutzer/{kuerzel}/passwort";
    private const string Abgewiesen = "benutzer.verwaltung-abgewiesen grund={Grund}";
    private const string Koerperfeld = "neues";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, string, Task<IResult>> setze = SetzeAsync;
        app.MapPut(Pfad, setze).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Setzt als Superadmin einem anderen Benutzer ein neues Passwort: er muss es bei der nächsten Anmeldung ersetzen, " +
                "seine Sitzungen enden, seine API-Keys pausieren bis dahin.")
            .BeschreibeKoerper<Passwortsetzeingabe>().Produces(204)
            .Fehler(400, "anfrage.ungueltig | passwort.zu-kurz | passwort.zu-lang")
            .Fehler(403, "recht.fehlt | anmeldung.sitzung-erforderlich").Fehler(404, "benutzer.unbekannt")
            .Fehler(409, "benutzer.superadmin-nur-notweg | benutzer.geloescht").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    // Reihenfolge (R00036): Recht vor Körper, Form und Datenbank — wer nicht verwalten darf, erfährt nichts über Grenzen oder Ziele.
    private async Task<IResult> SetzeAsync(HttpContext kontext, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var darfBenutzerVerwalten = Instanzrecht.DarfBenutzerVerwalten(aufrufer);
        if (!darfBenutzerVerwalten)
        {
            return Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht");
        }

        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json", "kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross", "zu-gross");
        }

        var neues = LiesNeuesPasswort(inhalt);
        if (neues is null)
        {
            return Abweisen(kontext, StatusCodes.Status400BadRequest, "anfrage.ungueltig", "ungueltig");
        }

        var ergebnis = await passwortSetzen.SetzeAsync(aufrufer, kuerzel, neues, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis, kuerzel);
    }

    private static string? LiesNeuesPasswort(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var anzahlFelder = dokument.RootElement.EnumerateObject().Count(feld => feld.NameEquals(Koerperfeld));
        var kommtGenauEinmal = anzahlFelder == 1;
        if (!kommtGenauEinmal)
        {
            return null;
        }

        return Jsonanfrage.Textfeld(dokument, Koerperfeld);
    }

    private static IResult Beantworte(HttpContext kontext, Passwortsetzergebnis ergebnis, string kuerzel)
    {
        switch (ergebnis.Ausgang)
        {
            case Passwortsetzausgang.Gesetzt:
                Log.Information("benutzer.passwort-gesetzt kuerzel={Kuerzel} beendeteSitzungen={BeendeteSitzungen}", kuerzel.ToLowerInvariant(),
                    ergebnis.BeendeteSitzungen);
                return Results.NoContent();
            case Passwortsetzausgang.KeinRecht:
                return Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht");
            case Passwortsetzausgang.PasswortZuKurz:
                return Abweisen(kontext, StatusCodes.Status400BadRequest, "passwort.zu-kurz", "ungueltig");
            case Passwortsetzausgang.PasswortZuLang:
                return Abweisen(kontext, StatusCodes.Status400BadRequest, "passwort.zu-lang", "ungueltig");
            case Passwortsetzausgang.Unbekannt:
                return Abweisen(kontext, StatusCodes.Status404NotFound, "benutzer.unbekannt", "unbekannt");
            case Passwortsetzausgang.SuperadminNurNotweg:
                return Abweisen(kontext, StatusCodes.Status409Conflict, "benutzer.superadmin-nur-notweg", "superadmin");
            case Passwortsetzausgang.Geloescht:
                return Abweisen(kontext, StatusCodes.Status409Conflict, "benutzer.geloescht", "geloescht");
            default:
                throw new InvalidOperationException($"Unbekannter Ausgang des Passwortsetzens: {ergebnis.Ausgang}.");
        }
    }

    private static IResult Abweisen(HttpContext kontext, int status, string fehlercode, string grund)
    {
        Log.Information(Abgewiesen, grund);
        return Results.Json(Abweisung.Merke(kontext, fehlercode), statusCode: status);
    }

    private sealed record Passwortsetzeingabe([property: JsonRequired] string Neues);
}
