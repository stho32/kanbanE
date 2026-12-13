using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Personen;

// Nur mit Sitzung (kein .AuchMitKey(), keine Freigabe unter der Passwortpflicht): ein Key bekommt 403 vor dem Weg (Angriffsmatrix I0206 A3, A5).
// Reihenfolge (A9): Herkunft und Ausweis in der Kette, dann Recht (vor Inhaltstyp, Größe und Körper: wer nicht darf, erfährt nichts), dann Inhaltstyp,
// Größe, Körper, im Interactor Form, Person, Zustand, Anmeldename. Der Adapter hat keine Fachlogik.
internal sealed class Anmeldungsendpunkt(AnmeldungEinrichten anmeldungEinrichten)
{
    public const string Pfad = "/api/personen/{kuerzel}/anmeldung";
    private const string Abgewiesen = "benutzer.anmeldung-abgewiesen grund={Grund}";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, string, Task<IResult>> richteEin = RichteEinAsync;
        app.MapPost(Pfad, richteEin).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Richtet als Superadmin mit Sitzung einer aktiven Person der Art Mensch ohne Benutzer eine Anmeldung ein: Anmeldename und Erstpasswort; " +
                "die Person behält Id, Kürzel, Name und Zuständigkeiten, beim ersten Anmelden muss sie ein eigenes Passwort wählen. Agenten, Personen mit " +
                "Benutzer und stillgelegte Personen werden abgewiesen. Das Kürzel im Pfad trifft binär genau eine Person. Die Antwort nennt das Passwort nie.")
            .BeschreibeKoerper<Anmeldungseingabe>().Produces<Anmeldungsantwort>(201)
            .Fehler(400, "anfrage.ungueltig | anmeldename.ungueltig | passwort.zu-kurz | passwort.zu-lang")
            .Fehler(403, "recht.fehlt | anmeldung.sitzung-erforderlich").Fehler(404, "person.unbekannt")
            .Fehler(409, "person.ist-agent | person.hat-benutzer | benutzer.geloescht | person.stillgelegt | benutzer.anmeldename-vergeben")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private async Task<IResult> RichteEinAsync(HttpContext kontext, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var darfEinrichten = Instanzrecht.DarfAnmeldungEinrichten(aufrufer);
        if (!darfEinrichten)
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

        var eingabe = Anmeldungseingabe.Lies(inhalt);
        if (eingabe is null)
        {
            return Abweisen(kontext, StatusCodes.Status400BadRequest, "anfrage.ungueltig", "ungueltig");
        }

        var ergebnis = await anmeldungEinrichten.AusfuehrenAsync(aufrufer, kuerzel, eingabe.Anmeldename, eingabe.Passwort, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, Anmeldungseinrichtung ergebnis) => ergebnis switch
    {
        Anmeldungseinrichtung.Eingerichtet eingerichtet => BestaetigeEinrichtung(eingerichtet),
        Anmeldungseinrichtung.KeinRecht => Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht"),
        Anmeldungseinrichtung.Ungueltig ungueltig => Abweisen(kontext, StatusCodes.Status400BadRequest, ungueltig.Fehlercode, ungueltig.Fehlercode),
        Anmeldungseinrichtung.Unbekannt => Abweisen(kontext, StatusCodes.Status404NotFound, "person.unbekannt", "unbekannt"),
        Anmeldungseinrichtung.Abgewiesen abgewiesen => Abweisen(kontext, StatusCodes.Status409Conflict, abgewiesen.Fehlercode, abgewiesen.Fehlercode),
        _ => throw new InvalidOperationException("Unbekannter Ausgang des Einrichtens einer Anmeldung.")
    };

    // Das Protokoll nennt Ids, nie Kürzel, Anmeldename, Name oder Passwort; der Ereignisname steht als Text am Anfang der Zeile.
    private static IResult BestaetigeEinrichtung(Anmeldungseinrichtung.Eingerichtet eingerichtet)
    {
        Log.Information("benutzer.anmeldung-eingerichtet benutzerId={BenutzerId} personId={PersonId} wieder=false", eingerichtet.BenutzerId, eingerichtet.PersonId);
        return Results.Json(new Anmeldungsantwort(eingerichtet.Kuerzel, eingerichtet.Anmeldename, false), statusCode: StatusCodes.Status201Created);
    }

    private static IResult Abweisen(HttpContext kontext, int status, string fehlercode, string grund)
    {
        Log.Information(Abgewiesen, grund);
        return Results.Json(Abweisung.Merke(kontext, fehlercode), statusCode: status);
    }

    internal sealed record Anmeldungsantwort(string Kuerzel, string Anmeldename, bool Wiedereingerichtet);
}
