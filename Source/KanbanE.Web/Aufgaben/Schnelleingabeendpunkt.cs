using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben.Schnelleingabe;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;
using Serilog.Events;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter der Vorschau (I0095): liest `text` und `board`, ruft den Interactor und bildet sein Ergebnis ab. Nur mit Sitzung (kein API-Key: die Vorschau gehört
// zur Oberfläche). Das Protokoll nennt Benutzer, Board und Zählungen, nie den Wortlaut des Textes.
internal static class Schnelleingabeendpunkt
{
    private const string Pfad = "/api/aufgaben/schnelleingabe";
    private const string Abgewiesen = "schnelleingabe.abgewiesen benutzerId={BenutzerId} grund={Grund} boardId={BoardId}";
    private const string Berechnet = "schnelleingabe.vorschau benutzerId={BenutzerId} boardId={BoardId} erkannt={Erkannt} text={Text}";
    private const string KeinBoard = "keines";

    public static void Bilde(IEndpointRouteBuilder app, SchnelleingabeVorschau vorschau)
    {
        Func<HttpContext, Task<IResult>> handler = kontext => VorschauAsync(kontext, vorschau);
        app.MapPost(Pfad, handler).Wirkung(Wirkungen.BoardBearbeiten)
            .Beschreibe("Zeigt, wie eine Schnelleingabe gedeutet würde, ohne etwas anzulegen: Titel, Zuständige, Klasse, Labels, Fälligkeit, Herkunft, nicht erkannte Wörter und Fehler.")
            .BeschreibeKoerper<Vorschaueingabe>().Produces<Vorschauantwort>(200)
            .Fehler(400, "anfrage.ungueltig | board.fehlt | schnelleingabe.zu-lang")
            .Fehler(403, "recht.fehlt | anmeldung.sitzung-erforderlich").Fehler(404, "board.nicht-gefunden")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> VorschauAsync(HttpContext kontext, SchnelleingabeVorschau vorschau)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Weise(kontext, benutzer, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Weise(kontext, benutzer, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var anfrage = new Vorschauanfrage(Jsonanfrage.Textfeld(dokument, "text"), Jsonanfrage.Textfeld(dokument, "board"));
        var ergebnis = await vorschau.AusfuehrenAsync(benutzer, anfrage, kontext.RequestAborted);
        return ergebnis switch
        {
            Vorschauergebnis.Bild bild => Antworte(benutzer, bild),
            Vorschauergebnis.OhneBoard => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "board.fehlt"),
            Vorschauergebnis.OhneSichtbaresBoard => Weise(kontext, benutzer, StatusCodes.Status404NotFound, "board.nicht-gefunden"),
            Vorschauergebnis.OhneBearbeitungsrecht ohneRecht => Weise(kontext, benutzer, StatusCodes.Status403Forbidden, "recht.fehlt", ohneRecht.BoardId),
            Vorschauergebnis.TextUngueltig ungueltig => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "anfrage.ungueltig", ungueltig.BoardId),
            Vorschauergebnis.ZuLang zuLang => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "schnelleingabe.zu-lang", zuLang.BoardId),
            _ => throw new InvalidOperationException("Der Ausgang der Vorschau ist unbekannt.")
        };
    }

    // Nur Zahlen und Kennungen: erkannt sind Wörter, die ein Feld wurden; Text sind die, die Titelbestandteil blieben, obwohl sie wie ein Feld aussahen.
    private static IResult Antworte(AngemeldeterBenutzer benutzer, Vorschauergebnis.Bild ergebnis)
    {
        var bild = ergebnis.Inhalt;
        var erkannt = bild.Zustaendige.Count + bild.Labels.Count + bild.Herkunft.Count + (bild.Klasse is null ? 0 : 1) + (bild.Faellig is null ? 0 : 1);
        Log.Information(Berechnet, benutzer.Id, ergebnis.BoardId, erkannt, bild.Text.Count);
        return Results.Json(Vorschauantwort.Aus(bild));
    }

    private static IResult Weise(HttpContext kontext, AngemeldeterBenutzer benutzer, int status, string grund, int? boardId = null)
    {
        object board = KeinBoard;
        if (boardId is int bekannt)
        {
            board = bekannt;
        }

        var stufe = LogEventLevel.Information;
        if (status == StatusCodes.Status413PayloadTooLarge)
        {
            stufe = LogEventLevel.Warning;
        }

        Log.Write(stufe, Abgewiesen, benutzer.Id, grund, board);
        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Vorschaueingabe([property: JsonRequired] string Text, [property: JsonRequired] string Board);

    internal sealed record Vorschauantwort(string Titel, IReadOnlyList<Vorschauantwort.Person> Zustaendige, Vorschauantwort.Klasseangabe? Klasse, IReadOnlyList<string> Labels,
        string? Faellig, IReadOnlyList<Vorschauantwort.Herkunftsangabe> Herkunft, IReadOnlyList<string> Text, IReadOnlyList<Vorschauantwort.Fehlerangabe> Fehler)
    {
        public static Vorschauantwort Aus(Vorschaubild bild) => new(bild.Titel, bild.Zustaendige.Select(person => new Person(person.Kuerzel, person.Name)).ToList(),
            bild.Klasse is null ? null : new Klasseangabe(bild.Klasse.Schluessel, bild.Klasse.Bezeichnung, bild.Klasse.Farbe), bild.Labels, bild.Faellig,
            bild.Herkunft.Select(herkunft => new Herkunftsangabe(herkunft.Anwendung, herkunft.Verweis)).ToList(), bild.Text,
            bild.Fehler.Select(fehler => new Fehlerangabe(fehler.Feld, fehler.Code, fehler.Kuerzel)).ToList());

        public sealed record Person(string Kuerzel, string Name);

        public sealed record Klasseangabe(string Schluessel, string Bezeichnung, string Farbe);

        public sealed record Herkunftsangabe(string Anwendung, string Verweis);

        public sealed record Fehlerangabe(string Feld, string Code, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Kuerzel);
    }
}
