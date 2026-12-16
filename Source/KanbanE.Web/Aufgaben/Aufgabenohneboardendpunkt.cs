using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.OhneBoard;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00164, ADR-0108 Festlegung 2): `POST /api/aufgaben/ohne-board` legt eine Aufgabe ohne Board, Platz und Nummer an. Wirkung `offen`: jeder Angemeldete, mit Sitzung
// oder Key, nicht bei Passwortpflicht. Reihenfolge der Abweisungen wie am Bestandsweg: Ausweis, Herkunft und Wer-Kopf vor dem Handler → 415 → 413 → Form des Körpers (400) → Eingabe
// (400). Der Körper ist ein geschlossener Vertrag {titel, zustaendige?}: jedes andere Feld — auch `board`, `spalte`, `zeitpunkt`, `key` —, jede andere Schreibweise und jedes
// doppelte Feld ist 400 `anfrage.ungueltig`, damit ein vergessenes Board nie still boardlos anlegt. Das Protokoll nennt nie den Titel.
internal static class Aufgabenohneboardendpunkt
{
    private const string Pfad = "/api/aufgaben/ohne-board";
    private const string AngelegtZeile = "aufgabe.ohne-board-angelegt benutzerId={BenutzerId} aufgabeId={AufgabeId}";
    private static readonly string[] ErlaubteFelder = ["titel", "zustaendige"];

    public static void Bilde(IEndpointRouteBuilder app, AufgabeOhneBoardAnlegen aufgabeOhneBoardAnlegen)
    {
        Func<HttpContext, Task<IResult>> handler = kontext => LegeAnAsync(kontext, aufgabeOhneBoardAnlegen);
        app.MapPost(Pfad, handler).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Legt eine Aufgabe ohne Board an: ohne Platz und ohne Nummer; die Nummer bekommt sie beim ersten Platz auf einem Board. Nur titel und zustaendige, jedes andere Feld ist 400.")
            .BeschreibeKoerper<Aufgabeneingabe>().Produces<Ohneboardantwort>(201)
            .Fehler(400, "anfrage.ungueltig | titel.ungueltig | zustaendige.ungueltig | zustaendige.unbekannt | zustaendige.stillgelegt")
            .Fehler(401, "anmeldung.erforderlich").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, AufgabeOhneBoardAnlegen aufgabeOhneBoardAnlegen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Aufgabenendpunkt.Weise(kontext, benutzer, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Aufgabenendpunkt.Weise(kontext, benutzer, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        var istUngueltig = dokument is null || !HatNurErlaubteFelder(dokument.RootElement);
        if (dokument is null || istUngueltig)
        {
            return Aufgabenendpunkt.Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var zustaendige = Aufgabenendpunkt.LiesZustaendige(dokument.RootElement);
        if (zustaendige.IstUnlesbar)
        {
            return Aufgabenendpunkt.Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "zustaendige.ungueltig");
        }

        var anfrage = new OhneBoardAnfrage(Jsonanfrage.Textfeld(dokument, "titel"), zustaendige.Kuerzel);
        var ergebnis = await aufgabeOhneBoardAnlegen.AusfuehrenAsync(benutzer, anfrage, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    // Jede Eigenschaft einzeln, Namensvergleich ordinal: `Titel`, `"board"` oder ein Homoglyph sind unbekannt, ein doppelter Name ist mehrdeutig (Angriffsmatrix I0098 F1 bis F3).
    private static bool HatNurErlaubteFelder(JsonElement wurzel)
    {
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var eigenschaft in wurzel.EnumerateObject())
        {
            var istErlaubt = ErlaubteFelder.Contains(eigenschaft.Name, StringComparer.Ordinal);
            var istNeu = gesehen.Add(eigenschaft.Name);
            if (!istErlaubt || !istNeu)
            {
                return false;
            }
        }

        return true;
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, OhneBoardAnlageergebnis ergebnis) => ergebnis switch
    {
        OhneBoardAnlageergebnis.Angelegt angelegt => AntworteMitAufgabe(benutzer, angelegt),
        OhneBoardAnlageergebnis.TitelAbgelehnt => Aufgabenendpunkt.Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "titel.ungueltig"),
        OhneBoardAnlageergebnis.ZustaendigeAbgelehnt => Aufgabenendpunkt.Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "zustaendige.ungueltig"),
        OhneBoardAnlageergebnis.UnbekannteZustaendige => Aufgabenendpunkt.Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "zustaendige.unbekannt"),
        OhneBoardAnlageergebnis.StillgelegteZustaendige stillgelegte => Aufgabenendpunkt.WeiseStillgelegteAb(kontext, benutzer, stillgelegte.Kuerzel, null),
        _ => throw new InvalidOperationException("Der Ausgang des Anlegens ohne Board ist unbekannt.")
    };

    private static IResult AntworteMitAufgabe(AngemeldeterBenutzer benutzer, OhneBoardAnlageergebnis.Angelegt angelegt)
    {
        Log.Information(AngelegtZeile, benutzer.Id, angelegt.Id);
        var zustaendige = new List<string>(angelegt.Zustaendige.Kuerzelanzahl);
        foreach (var kuerzel in angelegt.Zustaendige)
        {
            zustaendige.Add(kuerzel);
        }

        return Results.Json(new Ohneboardantwort(angelegt.Id, null, angelegt.Titel, null, null, zustaendige.AsReadOnly()), statusCode: StatusCodes.Status201Created);
    }

    // Die Form von `Aufgabenantwort`, mit leerer Nummer, leerem Board und leerer Spalte: es gibt noch keinen Platz.
    private sealed record Ohneboardantwort(Guid Id, Nummernantwort? Nummer, string Titel, string? Board, Aufgabenantwort.Spaltenangabe? Spalte,
        ReadOnlyCollection<string> Zustaendige);

    private sealed record Aufgabeneingabe([property: JsonRequired] string Titel, IReadOnlyList<string>? Zustaendige = null);
}
