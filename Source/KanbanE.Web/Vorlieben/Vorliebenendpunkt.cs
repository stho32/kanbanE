using System.Text.Json;
using KanbanE.BL.Vorlieben;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Vorlieben;

// Nur mit Sitzung (kein .AuchMitKey(), keine Freigabe unter der Passwortpflicht): ein Key bekommt 403 vor dem Weg, auch bei schlechtem Körper
// (Angriffsmatrix I0163 A5, A6). Der Benutzer steht nur in der Sitzung: kein Pfadteil, keine Abfrage, kein Körperfeld und kein Kopf wählt einen anderen.
// Reihenfolge: Herkunft und Ausweis in der Kette, dann Inhaltstyp, Größe, Körperform, Feldliste, Wert. Nichts im Protokoll nennt den Wert oder einen Feldnamen
// aus dem Körper.
internal sealed class Vorliebenendpunkt(VorliebenSetzen setzen)
{
    public const string Pfad = "/api/wer/vorlieben";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, Task<IResult>> route = SetzeAsync;
        app.MapPatch(Pfad, route).Wirkung(Wirkungen.Eigen)
            .Beschreibe("Setzt als angemeldeter Benutzer mit Sitzung das eigene Thema (system, hell oder dunkel) und/oder tastenkuerzel (true/false) und antwortet mit dem vollständigen Satz der " +
                "Vorlieben. Das Ziel ist immer der Benutzer der Sitzung; ein API-Key liest den Satz über GET /api/wer, setzt ihn aber nicht.")
            .BeschreibeKoerper<Vorliebeneingabe>().Produces<Vorliebenantwort>()
            .Fehler(400, "anfrage.ungueltig | vorlieben.ungueltig").Fehler(403, "anmeldung.sitzung-erforderlich")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json").Fehler(503, "vorlieben.ueberlastet");
    }

    private async Task<IResult> SetzeAsync(HttpContext kontext)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, benutzer.Id, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, benutzer.Id, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        var felder = LiesFelder(inhalt);
        if (felder is null)
        {
            return Abweisen(kontext, benutzer.Id, StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var ergebnis = await setzen.SetzeAsync(benutzer.Id, felder, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis, felder);
    }

    private static List<Vorliebenfeld>? LiesFelder(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var felder = new List<Vorliebenfeld>();
        foreach (var eigenschaft in dokument.RootElement.EnumerateObject())
        {
            string? text = null;
            if (eigenschaft.Value.ValueKind == JsonValueKind.String)
            {
                text = eigenschaft.Value.GetString();
            }

            bool? wahrheitswert = null;
            if (eigenschaft.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                wahrheitswert = eigenschaft.Value.GetBoolean();
            }
            felder.Add(new Vorliebenfeld(eigenschaft.Name, text, wahrheitswert));
        }

        return felder;
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Vorliebenergebnis ergebnis, List<Vorliebenfeld> felder) => ergebnis switch
    {
        Vorliebenergebnis.Gesetzt gesetzt => BestaetigeGesetzt(benutzerId, gesetzt.Satz, felder),
        Vorliebenergebnis.FormUngueltig => Abweisen(kontext, benutzerId, StatusCodes.Status400BadRequest, "anfrage.ungueltig"),
        Vorliebenergebnis.WertUngueltig => Abweisen(kontext, benutzerId, StatusCodes.Status400BadRequest, "vorlieben.ungueltig"),
        Vorliebenergebnis.Ueberlastet => Ueberlastet(kontext, benutzerId),
        _ => throw new InvalidOperationException("Unbekannter Ausgang des Setzens der Vorlieben.")
    };

    // Das Protokoll nennt die Benutzer-ID und den Feldnamen, nie den Wert (Leitplanke 11).
    private static IResult BestaetigeGesetzt(int benutzerId, Anzeigevorlieben satz, List<Vorliebenfeld> felder)
    {
        var namen = felder switch
        {
            [{ Name: "thema" }] => "thema",
            [{ Name: "tastenkuerzel" }] => "tastenkuerzel",
            [_, _] => "thema,tastenkuerzel",
            _ => throw new InvalidOperationException("Unbekannte Vorliebenänderung.")
        };
        Log.Information("vorlieben.gesetzt benutzer={Benutzer} felder={Felder}", benutzerId, namen);
        return Results.Json(Vorliebenantwort.Aus(satz));
    }

    private static IResult Ueberlastet(HttpContext kontext, int benutzerId)
    {
        Log.Warning("vorlieben.abgewiesen benutzer={Benutzer} grund={Grund}", benutzerId, "vorlieben.ueberlastet");
        return Bremsantwort.Ueberlastet(kontext.Response, "vorlieben.ueberlastet");
    }

    private static IResult Abweisen(HttpContext kontext, int benutzerId, int status, string grund)
    {
        Log.Information("vorlieben.abgewiesen benutzer={Benutzer} grund={Grund}", benutzerId, grund);
        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    // Eine Teiländerung: weitere Vorlieben kommen als weitere, ebenfalls nicht verlangte Felder dazu. Eine leere Änderung lehnt der Interactor ab.
    private sealed record Vorliebeneingabe(string? Thema = null, bool? Tastenkuerzel = null);
}
