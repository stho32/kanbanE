using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter der Handlungen an den Anwendungen eines Boards (A00135, ADR-0083): Binden und Lösen nur Administrator des Boards und Superadmin, nur mit Sitzung — kein .AuchMitKey(), ein Key
// bekommt 403 vor Pfad und Board (Angriffsmatrix I0078 A). Reihenfolge der Abweisung: 401 → 403 Sitzung → 400 Kürzel → 404 Board → 403 Recht → 400 Körper → 400 Anwendung unbekannt.
// Beide Wege lesen keinen Körper; die Anwendungen des Boards liest jeder, der das Board sieht, mit dem Board selbst (GET /api/boards/{slug}). Kürzel und Namen stehen nie im Protokoll.
internal static class Anwendungsbindungsendpunkt
{
    private const string Einzeln = "/api/boards/{slug}/anwendungen/{kuerzel}";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string BoardUnbekannt = "board.nicht-gefunden";
    private const string UngueltigeForm = "anfrage.ungueltig";
    private const string KuerzelUngueltig = "anwendung.kuerzel-ungueltig";
    private const string AnwendungUnbekannt = "bindung.anwendung-unbekannt";
    private const string Verboten = KeinRecht + " | " + SitzungErforderlich;
    private const string Anfragefehler = KuerzelUngueltig + " | " + UngueltigeForm + " | " + AnwendungUnbekannt;

    public static void Bilde(IEndpointRouteBuilder app, Anwendungsbindungszugang zugang, AnwendungBinden binden, AnwendungLoesen loesen)
    {
        app.MapPut(Einzeln, (HttpContext kontext, string slug, string kuerzel) => FuehreAusAsync(kontext, slug, kuerzel, zugang, binden.AusfuehrenAsync, bindet: true))
            .Beschreibe("Bindet das Board an eine Anwendung des Registers, ohne Körper; Administrator mit Sitzung. Ein zweites Binden ändert nichts.")
            .Produces<Anwendungsbindungsantwort>().Fehler(400, Anfragefehler).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt);
        app.MapDelete(Einzeln, (HttpContext kontext, string slug, string kuerzel) => FuehreAusAsync(kontext, slug, kuerzel, zugang, loesen.AusfuehrenAsync, bindet: false))
            .Beschreibe("Löst die Bindung des Boards an eine Anwendung des Registers, ohne Körper; Administrator mit Sitzung. Ist das Board nicht gebunden, ändert sich nichts.")
            .Produces(204).Fehler(400, Anfragefehler).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt);
    }

    private static async Task<IResult> FuehreAusAsync(HttpContext kontext, string slug, string kuerzel, Anwendungsbindungszugang zugang,
        Func<KanbanE.BL.Benutzer.AngemeldeterBenutzer, Einstellungszugriff.Erlaubt, string, CancellationToken, Task<Anwendungsbindungsergebnis>> handlung, bool bindet)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Anwendungsbindungszugang.HatSitzung(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        var meldung = Anwendungsbindungszugang.PruefeKuerzel(kuerzel);
        if (meldung is not null)
        {
            return WeiseAb(kontext, 400, meldung);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var hatKoerper = await HatKoerperAsync(kontext);
        if (hatKoerper)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var ergebnis = await handlung(benutzer, erlaubt, kuerzel, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis, bindet);
    }

    // Der Weg liest keinen Körper: höchstens ein Byte wird gelesen, jedes Byte ist ein Fehler (ein leerer Körper mit Standardkopf ist keiner).
    private static async Task<bool> HatKoerperAsync(HttpContext kontext)
    {
        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, 0);
        return inhalt is null || inhalt.Length > 0;
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Anwendungsbindungsergebnis ergebnis, bool bindet)
    {
        switch (ergebnis)
        {
            case Anwendungsbindungsergebnis.Gebunden gebunden:
                Log.Information("board.bindung gebunden boardId={BoardId} anwendungId={AnwendungId} benutzerId={BenutzerId}", gebunden.BoardId, gebunden.AnwendungId, benutzerId);
                return Results.Ok(new Anwendungsbindungsantwort([.. gebunden.Anwendungen]));
            case Anwendungsbindungsergebnis.Geloest geloest:
                Log.Information("board.bindung geloest boardId={BoardId} anwendungId={AnwendungId} benutzerId={BenutzerId}", geloest.BoardId, geloest.AnwendungId, benutzerId);
                return Results.NoContent();
            case Anwendungsbindungsergebnis.Unveraendert unveraendert:
                return bindet ? Results.Ok(new Anwendungsbindungsantwort([.. unveraendert.Anwendungen])) : Results.NoContent();
            default:
                return WeiseAbNachErgebnis(kontext, ergebnis);
        }
    }

    private static IResult WeiseAbNachErgebnis(HttpContext kontext, Anwendungsbindungsergebnis ergebnis) => ergebnis switch
    {
        Anwendungsbindungsergebnis.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Anwendungsbindungsergebnis.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Anwendungsbindungsergebnis.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        Anwendungsbindungsergebnis.KuerzelUngueltig ungueltig => WeiseAb(kontext, 400, ungueltig.Fehlercode),
        Anwendungsbindungsergebnis.AnwendungUnbekannt unbekannt => WeiseAb(kontext, 400, AnwendungUnbekannt, unbekannt.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Anwendungsbindung ist unbekannt.")
    };

    private static IResult WeiseAbNachZugriff(HttpContext kontext, Einstellungszugriff zugriff) => zugriff switch
    {
        Einstellungszugriff.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Einstellungszugriff.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Einstellungszugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung der Anwendungsbindung ist unbekannt.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        var antwort = Abweisung.Merke(kontext, grund);
        Protokolliere(grund, boardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(antwort, statusCode: status);
    }

    // Der Grund steht im Protokoll, nie ein Kürzel oder ein Name.
    private static void Protokolliere(string grund, int? boardId)
    {
        if (boardId is int id)
        {
            Log.Information("board.bindung.abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.bindung.abgewiesen grund={Grund}", grund);
        }
    }

    private static void SchliesseBeiEinsPunktEins(HttpContext kontext)
    {
        var istHttpEinsPunktEins = kontext.Request.Protocol == "HTTP/1.1";
        if (istHttpEinsPunktEins)
        {
            kontext.Response.Headers.Connection = "close";
        }
    }

    internal sealed record Anwendungsbindungsantwort(GebundeneAnwendung[] Anwendungen);
}
