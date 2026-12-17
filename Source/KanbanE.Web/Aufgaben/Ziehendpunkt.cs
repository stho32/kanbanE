using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00166, ADR-0110): mit Sitzung oder Key. Reihenfolge der Abweisungen: 401 → 415 → 413 → Körper (400 anfrage.ungueltig, 400 spalte.ungueltig) → Form des Kopfes
// X-KanbanE-Instanz (400 instanz.ungueltig, auch ohne Sicht) → die Transaktion des Interactors (404 vor 403 vor 400 instanz.fehlt). Das Protokoll nennt nie Kennung
// oder Spaltennamen, nur Ids und Längen.
internal static class Ziehendpunkt
{
    private const string Gezogen = "aufgabe.gezogen boardId={BoardId} aufgabeId={AufgabeId} benutzerId={BenutzerId} ergebnis={Ergebnis} vonSpalteId={VonSpalteId} nachSpalteId={NachSpalteId} kandidaten={Kandidaten} instanzLaenge={InstanzLaenge}";
    private const string Leer = "aufgabe.ziehen-leer boardId={BoardId} benutzerId={BenutzerId} vonSpalteId={VonSpalteId} kandidaten={Kandidaten}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeZiehen ziehen)
    {
        Func<HttpContext, string, Task<IResult>> handler = (kontext, slug) => ZieheAsync(kontext, slug, ziehen);
        app.MapPost(Pfadfeld.Ziehroute, handler).Wirkung(Wirkungen.BoardBearbeiten).AuchMitKey()
            .Beschreibe("Zieht die oberste freie Karte der Spalte von in die Folgespalte (oder nach), reserviert sie für die Instanz und macht die handelnde Person zuständig; 204 ohne Körper, wenn keine Karte frei ist.")
            .Kopf(Aufgabenreservierungsendpunkt.Instanzkopf, "Pflicht: Kennung der Instanz, 1–64 Zeichen aus A–Z a–z 0–9 . _ -, genau so geschrieben, höchstens einmal", erforderlich: true)
            .BeschreibeKoerper<Ziehkoerper>().Produces<Ziehantwort>()
            .Fehler(400, "anfrage.ungueltig | spalte.ungueltig | spalte.keine-folge | instanz.ungueltig | instanz.fehlt").Fehler(403, "recht.fehlt").Fehler(404, "board.nicht-gefunden")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    // HTTP/1.x: Kestrel erzwingt die Mindestrate je Anfrage. HTTP/2 kennt sie nicht: dort ist die Gesamtfrist die Karenz plus die Zeit, die die Mindestrate des Transports
    // für den Körper erlaubt; ein tröpfelnder Körper hält so weder Lesestrecke noch Worker länger als zwölf Sekunden (Angriffsmatrix I0038 E8).
    private static async Task<byte[]?> LiesKoerperAsync(HttpContext kontext)
    {
        var anfrage = kontext.Request;
        var istHttp1 = HttpProtocol.IsHttp10(anfrage.Protocol) || HttpProtocol.IsHttp11(anfrage.Protocol);
        if (istHttp1)
        {
            return await Jsonanfrage.LiesBegrenztAsync(anfrage, kontext.RequestAborted);
        }

        return await Jsonanfrage.LiesWachsendAsync(anfrage, kontext.RequestAborted, Jsonanfrage.HoechstgroesseInByte, Lesefrist);
    }

    private static readonly TimeSpan Lesefrist = TimeSpan.FromSeconds(12);

    private static async Task<IResult> ZieheAsync(HttpContext kontext, string slug, AufgabeZiehen ziehen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json");
        }

        var bytes = await LiesKoerperAsync(kontext);
        if (bytes is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        using var dokument = Jsonanfrage.LiesObjekt(bytes);
        if (dokument is null)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        var anfrage = Ziehanfrage.Lies(dokument.RootElement);
        if (anfrage is null)
        {
            return WeiseAb(kontext, 400, "spalte.ungueltig");
        }

        var kopfwerte = kontext.Request.Headers[Aufgabenreservierungsendpunkt.Instanzkopf].Select(wert => (string?)wert).ToList();
        var lesung = Instanzkennung.Lies(kopfwerte);
        if (lesung is Instanzlesung.Ungueltig)
        {
            return WeiseAb(kontext, 400, "instanz.ungueltig");
        }

        Instanzkennung? kennung = null;
        if (lesung is Instanzlesung.Gueltig gueltig)
        {
            kennung = gueltig.Kennung;
        }

        var ergebnis = await ziehen.AusfuehrenAsync(benutzer, slug, anfrage, kennung, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Ziehergebnis ergebnis) => ergebnis switch
    {
        Ziehergebnis.Gezogen gezogen => AntworteGezogen(benutzer, gezogen),
        Ziehergebnis.NichtsFrei leer => AntworteLeer(benutzer, leer),
        Ziehergebnis.OhneSichtbaresBoard => WeiseAb(kontext, 404, "board.nicht-gefunden"),
        Ziehergebnis.OhneBearbeitungsrecht ohneRecht => WeiseAb(kontext, 403, "recht.fehlt", ohneRecht.BoardId),
        Ziehergebnis.InstanzFehlt fehlt => WeiseAb(kontext, 400, "instanz.fehlt", fehlt.BoardId),
        Ziehergebnis.UngueltigeSpalte spalte => WeiseAb(kontext, 400, "spalte.ungueltig", spalte.BoardId),
        Ziehergebnis.KeineFolgespalte keine => WeiseAb(kontext, 400, "spalte.keine-folge", keine.BoardId),
        Ziehergebnis.DurchRegelAbgewiesen regel => WeiseAb(kontext, regel.Status, regel.Code, regel.BoardId),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ziehen einer Karte.")
    };

    private static IResult AntworteGezogen(AngemeldeterBenutzer benutzer, Ziehergebnis.Gezogen gezogen)
    {
        Log.Information(Gezogen, gezogen.BoardId, gezogen.Aufgabe, benutzer.Id, Artwort(gezogen.Art), gezogen.Von.Id, gezogen.Nach.Id, gezogen.Kandidaten,
            gezogen.Reservierung.Instanz.Length);
        return Results.Ok(new Ziehantwort(gezogen.Aufgabe, gezogen.Von, gezogen.Nach, gezogen.Reservierung));
    }

    private static IResult AntworteLeer(AngemeldeterBenutzer benutzer, Ziehergebnis.NichtsFrei leer)
    {
        Log.Information(Leer, leer.BoardId, benutzer.Id, leer.VonSpalteId, leer.Kandidaten);
        return Results.NoContent();
    }

    private static string Artwort(Reservierungsart art) => art switch
    {
        Reservierungsart.Neu => "neu",
        Reservierungsart.Verlaengert => "verlaengert",
        Reservierungsart.Uebernommen => "uebernommen",
        _ => throw new ArgumentOutOfRangeException(nameof(art), art, "Unbekannte Art.")
    };

    // Das Board steht nur in der Zeile, wenn der Benutzer es sehen darf; Kennung und Spaltenname nie.
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? board = null)
    {
        Log.Information("aufgabe.ziehen-abgewiesen boardId={BoardId} grund={Grund}", board, grund);
        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Ziehkoerper(string Von, string? Nach = null);

    private sealed record Ziehantwort(Guid Aufgabe, Ziehspalte Von, Ziehspalte Nach, KanbanE.BL.Reservierungen.Reservierungsbild Reservierung);
}
