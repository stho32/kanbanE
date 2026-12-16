using KanbanE.BL.Spaltenwechsel;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter (ADR-0111, R00157): `GET /api/boards/{slug}/spaltenwechsel` mit Sitzung oder Key. Die Namen der Abfrage werden dekodiert und genau (ordinal) gelesen, Form, Board und alles Weitere
// entscheidet der Interactor; Verborgenes, Archiviertes, Gelöschtes und Nichtvorhandenes antworten gleich. Das Protokoll nennt je Aufruf Benutzer, Zugang, die Namen der gesetzten Filter, limit,
// Zeilen und Abfragen, nie einen Wert des Aufrufers. `nr`, `weiter` und die Eingabe `nach` tragen die globale Ereignisnummer (Ausnahme 9 der Sichtbarkeitsliste, A00144).
internal static class Spaltenwechselendpunkt
{
    public const string Route = "/api/boards/{slug}/spaltenwechsel";
    private const string Gelesen = "spaltenwechsel.gelesen benutzerId={BenutzerId} zugang={Zugang} filter={Filter} limit={Limit} zeilen={Zeilen} abfragen={Abfragen}";
    private const string GrundFilter = "lesen.filter-ungueltig";
    private const string GrundLimit = "lesen.limit-ungueltig";
    private const string GrundCursor = "lesen.cursor-ungueltig";
    private const string GrundBoard = "board.nicht-gefunden";

    public static void Bilde(IEndpointRouteBuilder app, SpaltenwechselLesen lesen)
    {
        Func<HttpContext, string, Task<IResult>> liesWechsel = (kontext, slug) => LiesAsync(kontext, slug, lesen);
        app.MapGet(Route, liesWechsel).Wirkung(Wirkungen.BoardLesen).AuchMitKey()
            .Beschreibe("Liest die Spaltenwechsel eines sichtbaren Boards in zeitlicher Folge (Zeitpunkt, dann nr), seitenweise und gefiltert; je Wechsel Aufgabe, von, nach, zeitpunkt, person; jeder Name höchstens einmal. " +
                "Ein nachgetragener Wechsel steht an seinem fachlichen Platz und trägt nachgetragen. Eine Aufgabe, die der Aufrufer heute nicht sieht, steht nur mit ihrer Kennung da.")
            .Abfrage("aufgabe", "Kennung einer Aufgabe; nur ihre Wechsel auf diesem Board.")
            .Abfrage("ab", "Zeitpunkt mit Versatz (2026-12-02T00:00:00+01:00), einschließlich.")
            .Abfrage("bis", "Zeitpunkt mit Versatz, ausschließlich; nach ab.")
            .Abfragezahl("nachSpalte", "Id der Zielspalte; nur Wechsel in diese Spalte.")
            .Abfrage("nach", "Cursor aus weiter der vorigen Seite.")
            .Abfragezahl("limit", "1 bis 200 Wechsel je Seite (Vorgabe 50).")
            .Produces<Spaltenwechselantwort>()
            .Fehler(400, "lesen.filter-ungueltig | lesen.limit-ungueltig | lesen.cursor-ungueltig")
            .Fehler(404, "board.nicht-gefunden");
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string slug, SpaltenwechselLesen lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, slug, Abfragewerte.Aus(kontext.Request.QueryString), kontext.RequestAborted);
        return ergebnis switch
        {
            Wechselergebnis.Gelesen gelesen => Antworte(benutzer.Id, Anmeldepflicht.Zugangstext(benutzer.Zugang), gelesen),
            Wechselergebnis.FormFalsch falsch => Abgewiesen(kontext, 400, GrundZu(falsch.Grund)),
            Wechselergebnis.BoardUnbekannt => Abgewiesen(kontext, 404, GrundBoard),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens der Spaltenwechsel ist unbekannt.")
        };
    }

    private static string GrundZu(Wechselformgrund grund) => grund switch
    {
        Wechselformgrund.Filter => GrundFilter,
        Wechselformgrund.Cursor => GrundCursor,
        Wechselformgrund.Limit => GrundLimit,
        _ => throw new ArgumentOutOfRangeException(nameof(grund), grund, "Unbekannter Grund einer ungültigen Abfrage der Spaltenwechsel.")
    };

    private static IResult Abgewiesen(HttpContext kontext, int status, string grund) =>
        Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);

    private static IResult Antworte(int benutzerId, string zugang, Wechselergebnis.Gelesen gelesen)
    {
        var filter = string.Join(',', gelesen.Abfrage.Filternamen);
        Log.Information(Gelesen, benutzerId, zugang, filter, gelesen.Abfrage.Limit, gelesen.Seite.Wechsel.Count, gelesen.Mass.Abfragen);
        return Results.Ok(Spaltenwechselantwort.Aus(gelesen.Seite));
    }
}
