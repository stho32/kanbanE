using KanbanE.BL.Reservierungen;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00154, ADR-0099): mit Sitzung oder Key (I0037, kein .AuchBeiPasswortpflicht()). Reihenfolge der Abweisungen: Kennung der Aufgabe vor Körper
// vor der Form des Kopfes X-KanbanE-Instanz, alles vor der Datenbank; dort sichtbar (404) vor Recht (403) vor „Kennung fehlt“ (400). Kein Körper an diesen Wegen.
// Das Protokoll nennt nie die Kennung der Instanz, auch keine ungültige — nur ihre Länge (Leitplanke 11). Der Abfrageparameter beginn (R00165) gehört nur dem DELETE: gelesen wird er nach dem Instanzkopf,
// ebenfalls vor der Datenbank, und die Abweisung hängt nie von Sicht oder Recht ab; ungültig wird nie wie fehlend gelesen. Der Wert steht weder im Protokoll noch in der Antwort.
internal static class Aufgabenreservierungsendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/reservierung";
    public const string Instanzkopf = "X-KanbanE-Instanz";

    private const string Reserviert = "aufgabe.reserviert aufgabeId={AufgabeId} benutzerId={BenutzerId} ergebnis={Ergebnis} instanzLaenge={InstanzLaenge}";
    private const string Freigegeben = "aufgabe.freigegeben aufgabeId={AufgabeId} benutzerId={BenutzerId} ergebnis={Ergebnis}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeReservieren reservieren, AufgabeFreigeben freigeben)
    {
        Func<HttpContext, string, Task<IResult>> reserviere = (kontext, guid) => ReserviereAsync(kontext, guid, reservieren);
        Func<HttpContext, string, Task<IResult>> gibFrei = (kontext, guid) => GibFreiAsync(kontext, guid, freigeben);
        app.MapPost(Pfad, reserviere).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey()
            .Beschreibe("Reserviert die Aufgabe für die Instanz im Kopf X-KanbanE-Instanz (24 Stunden, wiederholbar zum Verlängern); eine fremde Instanz bekommt 409. Ohne Körper.")
            .Kopf(Instanzkopf, "Pflicht: Kennung der Instanz, 1–64 Zeichen aus A–Z a–z 0–9 . _ -, genau so geschrieben, höchstens einmal", erforderlich: true)
            .Produces<Reservierungsbild>()
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | instanz.ungueltig | instanz.fehlt").Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden")
            .Fehler(409, "reservierung.vergeben").Fehler(413, "anfrage.zu-gross");
        app.MapDelete(Pfad, gibFrei).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey()
            .Beschreibe("Gibt die Reservierung frei: die eigene Instanz oder jeder Mensch mit bearbeiten; ohne lebende Reservierung 204 ohne Wirkung. Ohne Körper.")
            .Kopf(Instanzkopf, "Kennung der Instanz, dieselbe Form; ein Agent braucht sie für die eigene Reservierung, ein Mensch nicht", erforderlich: false)
            .Abfrage("beginn", "Optional: der gesehene Beginn der Reservierung (Zeitpunkt mit Versatz); gilt eine andere, bleibt sie und die Antwort ist 409 reservierung.geaendert.")
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | instanz.ungueltig | beginn.ungueltig").Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden")
            .Fehler(409, "reservierung.vergeben | reservierung.geaendert").Fehler(413, "anfrage.zu-gross");
    }

    private static async Task<IResult> ReserviereAsync(HttpContext kontext, string guid, AufgabeReservieren reservieren)
    {
        var vorpruefung = await PruefeVorDerDatenbankAsync(kontext, guid, liestBeginn: false);
        if (vorpruefung.Abweisung is not null)
        {
            return vorpruefung.Abweisung;
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await reservieren.AusfuehrenAsync(benutzer, vorpruefung.Aufgabe!, vorpruefung.Kennung, kontext.RequestAborted);
        return BeantworteReservieren(kontext, benutzer, vorpruefung.Aufgabe!, ergebnis);
    }

    private static async Task<IResult> GibFreiAsync(HttpContext kontext, string guid, AufgabeFreigeben freigeben)
    {
        var vorpruefung = await PruefeVorDerDatenbankAsync(kontext, guid, liestBeginn: true);
        if (vorpruefung.Abweisung is not null)
        {
            return vorpruefung.Abweisung;
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await freigeben.AusfuehrenAsync(benutzer, vorpruefung.Aufgabe!, vorpruefung.Kennung, vorpruefung.Beginn, kontext.RequestAborted);
        return BeantworteFreigeben(kontext, benutzer, vorpruefung.Aufgabe!, ergebnis);
    }

    private static async Task<Vorpruefung> PruefeVorDerDatenbankAsync(HttpContext kontext, string guid, bool liestBeginn)
    {
        var aufgabe = Aufgabenkennung.Aus(guid);
        if (aufgabe is null)
        {
            return Vorpruefung.Abgewiesen(WeiseAb(kontext, 400, "aufgabe.ungueltig"));
        }

        var koerperfehler = await Leerkoerper.PruefeAsync(kontext);
        if (koerperfehler is not null)
        {
            return Vorpruefung.Abgewiesen(WeiseAb(kontext, koerperfehler.Status, koerperfehler.Grund));
        }

        var kopfwerte = kontext.Request.Headers[Instanzkopf].Select(wert => (string?)wert).ToList();
        var lesung = Instanzkennung.Lies(kopfwerte);
        if (lesung is Instanzlesung.Ungueltig)
        {
            return Vorpruefung.Abgewiesen(WeiseAb(kontext, 400, "instanz.ungueltig"));
        }

        Instanzkennung? kennung = null;
        if (lesung is Instanzlesung.Gueltig gueltig)
        {
            kennung = gueltig.Kennung;
        }

        DateTimeOffset? beginn = null;
        if (liestBeginn)
        {
            var beginnlesung = Freigabebeginn.Lies(Abfragewert.Aus(kontext.Request.Query["beginn"]));
            if (beginnlesung is Beginnlesung.Ungueltig)
            {
                return Vorpruefung.Abgewiesen(WeiseAb(kontext, 400, "beginn.ungueltig"));
            }

            beginn = (beginnlesung as Beginnlesung.Gueltig)?.Beginn;
        }

        return new Vorpruefung(aufgabe, kennung, beginn, null);
    }

    private static IResult BeantworteReservieren(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe,
        Reservierungsergebnis ergebnis) => ergebnis switch
    {
        Reservierungsergebnis.Reserviert reserviert => AntworteReserviert(benutzer, aufgabe, reserviert),
        Reservierungsergebnis.Vergeben => WeiseAb(kontext, 409, "reservierung.vergeben", aufgabe),
        Reservierungsergebnis.InstanzFehlt => WeiseAb(kontext, 400, "instanz.fehlt", aufgabe),
        Reservierungsergebnis.NichtGefunden => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Reservierungsergebnis.OhneBearbeitungsrecht => WeiseAb(kontext, 403, "recht.fehlt", aufgabe),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Reservieren einer Aufgabe.")
    };

    private static IResult BeantworteFreigeben(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe, Freigabeergebnis ergebnis) => ergebnis switch
    {
        Freigabeergebnis.Freigegeben => AntworteFreigegeben(benutzer, aufgabe, "freigegeben"),
        Freigabeergebnis.OhneSchloss => AntworteFreigegeben(benutzer, aufgabe, "ohne-schloss"),
        Freigabeergebnis.Vergeben => WeiseAb(kontext, 409, "reservierung.vergeben", aufgabe),
        Freigabeergebnis.Geaendert => AntworteGeaendert(kontext, benutzer, aufgabe),
        Freigabeergebnis.NichtGefunden => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Freigabeergebnis.OhneBearbeitungsrecht => WeiseAb(kontext, 403, "recht.fehlt", aufgabe),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Freigeben einer Reservierung.")
    };

    private static IResult AntworteReserviert(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe, Reservierungsergebnis.Reserviert reserviert)
    {
        Log.Information(Reserviert, aufgabe.Text, benutzer.Id, Artwort(reserviert.Art), reserviert.Bild.Instanz.Length);
        return Results.Ok(reserviert.Bild);
    }

    private static IResult AntworteFreigegeben(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe, string ergebnis)
    {
        Log.Information(Freigegeben, aufgabe.Text, benutzer.Id, ergebnis);
        return Results.NoContent();
    }

    private static IResult AntworteGeaendert(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe)
    {
        Log.Information(Freigegeben, aufgabe.Text, benutzer.Id, "geaendert");
        return Results.Json(Abweisung.Merke(kontext, "reservierung.geaendert"), statusCode: 409);
    }

    private static string Artwort(Reservierungsart art) => art switch
    {
        Reservierungsart.Neu => "neu",
        Reservierungsart.Verlaengert => "verlaengert",
        Reservierungsart.Uebernommen => "uebernommen",
        _ => throw new ArgumentOutOfRangeException(nameof(art), art, "Unbekannte Art.")
    };

    // Die Kennung der Aufgabe steht nur in der Zeile, wenn der Benutzer sie sehen darf; die Kennung der Instanz nie.
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, Aufgabenkennung? sichtbar = null)
    {
        if (sichtbar is not null)
        {
            Log.Information("aufgabe.abgewiesen grund={Grund} aufgabeId={AufgabeId}", grund, sichtbar.Text);
        }
        else
        {
            Log.Information("aufgabe.abgewiesen grund={Grund}", grund);
        }

        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Vorpruefung(Aufgabenkennung? Aufgabe, Instanzkennung? Kennung, DateTimeOffset? Beginn, IResult? Abweisung)
    {
        public static Vorpruefung Abgewiesen(IResult abweisung) => new(null, null, null, abweisung);
    }
}
