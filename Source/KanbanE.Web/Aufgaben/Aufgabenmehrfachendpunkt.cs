using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00182): POST /api/aufgaben/mehrere legt die Zeilen einer Liste als Aufgaben eines Boards an, 1 bis 5000, alles oder nichts. Reihenfolge der Tür nach ADR-0098
// Entscheidung 4: 401 (Pflicht der Anmeldung), 415, 413 vor dem Lesen und beim Lesen, Mindestrate, dann der Interactor mit UTF-8, Zählung, Wurzel, Recht und Form. Rechte und Antworten
// ohne Wert sind Byte für Byte die des Einzelwegs (404, 403); das Protokoll nennt Art, Zahlen und Index, nie einen Titel oder einen anderen Wert aus dem Körper.
internal static class Aufgabenmehrfachendpunkt
{
    private const string Pfad = "/api/aufgaben/mehrere";

    public static void Bilde(IEndpointRouteBuilder app, AufgabenGesammeltAnlegen anlegen)
    {
        Func<HttpContext, Task<IResult>> legeAn = kontext => LegeAnAsync(kontext, anlegen);
        app.MapPost(Pfad, legeAn).Wirkung(Wirkungen.BoardBearbeiten).AuchMitKey()
            .Beschreibe("Legt 1 bis 5000 Aufgaben eines Boards an, alles oder nichts; je Eintrag wie POST /api/aufgaben, erste Zeile oben. Wiederholen legt doppelt an.")
            .BeschreibeKoerper<Listeneingabe>().Produces<Listenantwort>(201)
            .FehlerMitEintrag(400, "titel.ungueltig | zustaendige.ungueltig | zustaendige.unbekannt | zustaendige.stillgelegt | klasse.unbekannt | labels.ungueltig | faellig.ungueltig "
                + "| herkunft.ungueltig | herkunft.anwendung-unbekannt | herkunft.zu-viele | anfrage.ungueltig",
                "sammel.leer | sammel.zu-gross | anfrage.ungueltig | board.fehlt | spalte.ungueltig | zustaendige.ungueltig")
            .Fehler(403, "recht.fehlt").Fehler(404, "board.nicht-gefunden").Fehler(409, "sammel.konflikt")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, AufgabenGesammeltAnlegen anlegen)
    {
        var (bytes, abweisung) = await Sammelendpunktshilfen.LiesKoerperAsync(kontext);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await anlegen.AusfuehrenAsync(benutzer, bytes!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Listenanlageergebnis ergebnis) => ergebnis switch
    {
        Listenanlageergebnis.Angelegt angelegt => AntworteAngelegt(kontext, benutzer, angelegt),
        Listenanlageergebnis.AnfrageUngueltig => WeiseAb(kontext, 400, "anfrage.ungueltig"),
        Listenanlageergebnis.ZuViele => WeiseAb(kontext, 400, "sammel.zu-gross"),
        Listenanlageergebnis.Leer => WeiseAb(kontext, 400, "sammel.leer"),
        Listenanlageergebnis.OhneBoard => WeiseAb(kontext, 400, "board.fehlt"),
        Listenanlageergebnis.KopfAbgelehnt kopf => WeiseAb(kontext, 400, kopf.Code),
        Listenanlageergebnis.EintragAbgelehnt eintrag => WeiseAb(kontext, 400, eintrag.Code, eintrag.Eintrag),
        Listenanlageergebnis.OhneSichtbaresBoard => WeiseAb(kontext, 404, "board.nicht-gefunden"),
        Listenanlageergebnis.OhneBearbeitungsrecht => WeiseAb(kontext, 403, "recht.fehlt"),
        Listenanlageergebnis.Konflikt => WeiseAb(kontext, 409, "sammel.konflikt"),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Anlegen einer Liste.")
    };

    private static IResult AntworteAngelegt(HttpContext kontext, AngemeldeterBenutzer benutzer, Listenanlageergebnis.Angelegt angelegt)
    {
        Log.Information("sammel.geschrieben art={Art} eintraege={Eintraege} neu={Neu} benutzerId={BenutzerId}", "anlegen", angelegt.Zeilen.Count, angelegt.Zeilen.Count, benutzer.Id);
        kontext.Response.Headers.CacheControl = "no-store";
        var zeilen = angelegt.Zeilen.Select(zeile => new Listenantwortzeile(zeile.Id, Nummernantwort.Aus(zeile.Nummer), zeile.Titel, true)).ToList();
        return Results.Json(new Listenantwort(angelegt.Board, new Aufgabenantwort.Spaltenangabe(angelegt.SpalteId, angelegt.Spaltenname), zeilen), statusCode: StatusCodes.Status201Created);
    }

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? eintrag = null) => Sammelendpunktshilfen.WeiseAb(kontext, status, grund, eintrag);

    private sealed record Listeneingabe(string Board, [property: System.Text.Json.Serialization.JsonRequired] Listeneintragseingabe[] Aufgaben, int? Spalte = null, string[]? Zustaendige = null);

    private sealed record Listeneintragseingabe(string Titel, string[]? Zustaendige = null, string? Klasse = null, string[]? Labels = null, string? Faellig = null,
        string[]? Herkunft = null);

    private sealed record Listenantwort(string Board, Aufgabenantwort.Spaltenangabe Spalte, IReadOnlyList<Listenantwortzeile> Aufgaben);

    private sealed record Listenantwortzeile(Guid Id, Nummernantwort Nummer, string Titel, bool Neu);
}
