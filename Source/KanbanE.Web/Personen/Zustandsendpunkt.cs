using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Personen;

// Nur mit Sitzung (kein .AuchMitKey(), keine Freigabe unter der Passwortpflicht): ein Key bekommt 403 vor dem Weg (Angriffsmatrix I0134 A4, A5).
// Reihenfolge (A9): Herkunft und Ausweis in der Kette, dann Inhaltstyp, Größe, Körper, Zielzustand, Person, Recht, Benutzer, gleicher Zustand.
internal sealed class Zustandsendpunkt(PersonZustandSetzen zustandSetzen)
{
    public const string Pfad = "/api/personen/{kuerzel}/zustand";
    private const string Abgewiesen = "person.zustand-abgewiesen grund={Grund}";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, string, Task<IResult>> setze = SetzeAsync;
        app.MapPut(Pfad, setze)
            .Beschreibe("Legt als angemeldeter Benutzer mit Sitzung eine Person still oder holt sie zurück; der gleiche Zielzustand ändert nichts und " +
                "antwortet wie ein Erfolg. Einen Agenten darf jeder, einen abgebildeten Menschen nur der Superadmin; eine Person mit Benutzer " +
                "wird nur über das Löschen ihres Benutzers stillgelegt. Die Art ändert sich nie.")
            .BeschreibeKoerper<Zustandseingabe>().Produces<Zustandsantwort>()
            .Fehler(400, "anfrage.ungueltig | zustand.ungueltig")
            .Fehler(403, "recht.fehlt | anmeldung.sitzung-erforderlich").Fehler(404, "person.unbekannt")
            .Fehler(409, "person.hat-benutzer | person.benutzer-geloescht").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private async Task<IResult> SetzeAsync(HttpContext kontext, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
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

        var eingabe = Zustandseingabe.Lies(inhalt);
        if (eingabe is null)
        {
            return Abweisen(kontext, StatusCodes.Status400BadRequest, "anfrage.ungueltig", "ungueltig");
        }

        var ergebnis = await zustandSetzen.AusfuehrenAsync(aufrufer, kuerzel, eingabe.Zustand, kontext.RequestAborted);
        return Beantworte(kontext, kuerzel, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, string kuerzel, Zustandssetzung ergebnis) => ergebnis switch
    {
        Zustandssetzung.Gesetzt gesetzt => BestaetigeWechsel(kuerzel, gesetzt.Person),
        Zustandssetzung.Unveraendert unveraendert => BestaetigeOhneWechsel(kuerzel, unveraendert.Person),
        Zustandssetzung.KeinRecht => Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht"),
        Zustandssetzung.Ungueltig => Abweisen(kontext, StatusCodes.Status400BadRequest, "zustand.ungueltig", "zustand-ungueltig"),
        Zustandssetzung.Unbekannt => Abweisen(kontext, StatusCodes.Status404NotFound, "person.unbekannt", "unbekannt"),
        Zustandssetzung.HatBenutzer => Abweisen(kontext, StatusCodes.Status409Conflict, "person.hat-benutzer", "hat-benutzer"),
        Zustandssetzung.BenutzerGeloescht => Abweisen(kontext, StatusCodes.Status409Conflict, "person.benutzer-geloescht", "benutzer-geloescht"),
        _ => throw new InvalidOperationException("Unbekannter Ausgang des Zustandswechsels.")
    };

    // Das Protokoll nennt Id und Art der Person, nie Kürzel oder Name; der Ereignisname steht als Text am Anfang der Zeile.
    private static IResult BestaetigeWechsel(string kuerzel, Personenmerkmale person)
    {
        var art = Personenangabenregel.ArtAlsText(person.Art);
        if (person.Zustand == Personenzustand.Stillgelegt)
        {
            Log.Information("person.stillgelegt personId={PersonId} art={Art}", person.Id, art);
        }
        else
        {
            Log.Information("person.zurueckgeholt personId={PersonId} art={Art}", person.Id, art);
        }

        return Results.Ok(Zustandsantwort.Aus(kuerzel, person));
    }

    private static IResult BestaetigeOhneWechsel(string kuerzel, Personenmerkmale person)
    {
        Log.Information("person.zustand-unveraendert personId={PersonId} art={Art}", person.Id, Personenangabenregel.ArtAlsText(person.Art));
        return Results.Ok(Zustandsantwort.Aus(kuerzel, person));
    }

    private static IResult Abweisen(HttpContext kontext, int status, string fehlercode, string grund)
    {
        Log.Information(Abgewiesen, grund);
        return Results.Json(Abweisung.Merke(kontext, fehlercode), statusCode: status);
    }

    private sealed record Zustandsantwort(string Kuerzel, string Name, string Art, string Zustand)
    {
        public static Zustandsantwort Aus(string kuerzel, Personenmerkmale person)
        {
            var zustand = "aktiv";
            if (person.Zustand == Personenzustand.Stillgelegt)
            {
                zustand = "stillgelegt";
            }

            return new Zustandsantwort(kuerzel, person.Name, Personenangabenregel.ArtAlsText(person.Art), zustand);
        }
    }
}
