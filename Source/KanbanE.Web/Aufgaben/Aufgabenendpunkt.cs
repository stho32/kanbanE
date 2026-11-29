using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter: liest den Rumpf in eine Aufgabenanfrage, ruft den Interactor und bildet sein Ergebnis auf Status und Rumpf ab.
// Das Protokoll nennt Board, Aufgabe und Ergebnis, nie den Titel.
internal static class Aufgabenendpunkt
{
    private const string Pfad = "/api/aufgaben";
    private const string Abgewiesen = "aufgabe.abgewiesen grund={Grund} boardId={BoardId} aufgabeId={AufgabeId}";
    private const string KeinBoard = "keines";
    private const string KeineAufgabe = "keine";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeAnlegen aufgabeAnlegen)
    {
        Func<HttpContext, Task<IResult>> handler = kontext => LegeAnAsync(kontext, aufgabeAnlegen);
        app.MapPost(Pfad, handler);
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, AufgabeAnlegen aufgabeAnlegen)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Weise(kontext, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Weise(kontext, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        var gelesen = LiesAnfrage(inhalt);
        if (gelesen.Fehler is not null)
        {
            return Weise(kontext, StatusCodes.Status400BadRequest, gelesen.Fehler);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aufgabeAnlegen.AusfuehrenAsync(benutzer, gelesen.Anfrage!, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    private static Lesung LiesAnfrage(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return Lesung.Mit("anfrage.ungueltig");
        }

        var zustaendige = LiesZustaendige(dokument.RootElement);
        if (zustaendige.IstUnlesbar)
        {
            return Lesung.Mit("zustaendige.ungueltig");
        }

        var spalte = LiesSpalte(dokument.RootElement);
        if (spalte.IstUnlesbar)
        {
            return Lesung.Mit("spalte.ungueltig");
        }

        var titel = Jsonanfrage.Textfeld(dokument, "titel");
        var board = Jsonanfrage.Textfeld(dokument, "board");
        return new Lesung(new Aufgabenanfrage(titel, board, zustaendige.Kuerzel, spalte.Id), null);
    }

    private static (bool IstUnlesbar, IReadOnlyList<string>? Kuerzel) LiesZustaendige(JsonElement wurzel)
    {
        var fehlt = !wurzel.TryGetProperty("zustaendige", out var feld) || feld.ValueKind == JsonValueKind.Null;
        if (fehlt)
        {
            return (false, null);
        }

        if (feld.ValueKind != JsonValueKind.Array)
        {
            return (true, null);
        }

        var kuerzel = new List<string>();
        foreach (var eintrag in feld.EnumerateArray())
        {
            var istText = eintrag.ValueKind == JsonValueKind.String;
            if (!istText)
            {
                return (true, null);
            }

            kuerzel.Add(eintrag.GetString()!);
        }

        return (false, kuerzel);
    }

    private static (bool IstUnlesbar, int? Id) LiesSpalte(JsonElement wurzel)
    {
        var fehlt = !wurzel.TryGetProperty("spalte", out var feld) || feld.ValueKind == JsonValueKind.Null;
        if (fehlt)
        {
            return (false, null);
        }

        var istGanzzahl = feld.ValueKind == JsonValueKind.Number && feld.TryGetInt32(out _);
        if (!istGanzzahl)
        {
            return (true, null);
        }

        return (false, feld.GetInt32());
    }

    private static IResult Beantworte(HttpContext kontext, Aufgabenanlageergebnis ergebnis) => ergebnis switch
    {
        Aufgabenanlageergebnis.AufgabeAngelegt angelegt => AntworteMitAufgabe(angelegt.Aufgabe),
        Aufgabenanlageergebnis.TitelAbgelehnt => Weise(kontext, StatusCodes.Status400BadRequest, "titel.ungueltig"),
        Aufgabenanlageergebnis.ZustaendigeAbgelehnt => Weise(kontext, StatusCodes.Status400BadRequest, "zustaendige.ungueltig"),
        Aufgabenanlageergebnis.OhneBoard => Weise(kontext, StatusCodes.Status400BadRequest, "board.fehlt"),
        Aufgabenanlageergebnis.UnzulaessigeSpalte spalte => Weise(kontext, StatusCodes.Status400BadRequest, "spalte.ungueltig", spalte.BoardId),
        Aufgabenanlageergebnis.UnbekannteZustaendige unbekannte => Weise(kontext, StatusCodes.Status400BadRequest, "zustaendige.unbekannt", unbekannte.BoardId),
        Aufgabenanlageergebnis.OhneBearbeitungsrecht ohneRecht => Weise(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", ohneRecht.BoardId),
        Aufgabenanlageergebnis.OhneSichtbaresBoard => Weise(kontext, StatusCodes.Status404NotFound, "board.nicht-gefunden"),
        _ => throw new InvalidOperationException("Der Ausgang des Anlegens einer Aufgabe ist unbekannt.")
    };

    private static IResult AntworteMitAufgabe(AngelegteAufgabe aufgabe)
    {
        Log.Information("aufgabe.angelegt aufgabeId={AufgabeId} boardId={BoardId} spalteId={SpalteId} nummer={Nummer}",
            aufgabe.Id, aufgabe.BoardId, aufgabe.SpalteId, aufgabe.Nummer);
        return Results.Json(Aufgabenantwort.Aus(aufgabe), statusCode: StatusCodes.Status201Created);
    }

    // Die Zeile nennt das Board nur, wenn der Interactor es dem Menschen zugestanden hat (ID, nie Slug oder Titel), und die fehlende Aufgabe.
    private static IResult Weise(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        object board = KeinBoard;
        if (boardId is int bekannt)
        {
            board = bekannt;
        }

        Log.Information(Abgewiesen, grund, board, KeineAufgabe);
        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Lesung(Aufgabenanfrage? Anfrage, string? Fehler)
    {
        public static Lesung Mit(string fehler) => new(null, fehler);
    }
}
