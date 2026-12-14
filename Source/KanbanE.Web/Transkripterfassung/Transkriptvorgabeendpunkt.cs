using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Protokoll;
using KanbanE.BL.Transkripterfassung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Transkripterfassung;

// Dünner Adapter (A00106, ADR-0059): Lesen für jeden Angemeldeten und jeden Key, Setzen nur mit Sitzung des Superadmins — der Setzweg trägt kein
// .AuchMitKey(), ein Key bekommt 403 vor dem Weg. Die Reihenfolge am Weg: Recht, Typ, Größe, Form; die Herkunft prüft die globale Regel für PUT.
internal sealed class Transkriptvorgabeendpunkt(TranskriptvorgabeLesen lesen, TranskriptvorgabeSetzen setzen)
{
    internal const string Pfad = "/api/transkripte/vorgabe";
    private const string KeinRecht = "recht.fehlt";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (Func<HttpContext, Task<IResult>>)LiesAsync).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Nennt die Vorgabe „Transkripte erfassen“ der Instanz (an oder aus) mit dem letzten Setzer und dem Zeitpunkt; solange niemand sie gesetzt hat, steht sie auf an und beide fehlen. " +
                "Sie gilt für jedes Board ohne eigenen Wert; welcher Wert für ein Board gilt, sagt GET /api/boards/{slug}/transkripte.")
            .Produces<Transkriptvorgabeantwort>();
        app.MapPut(Pfad, (Func<HttpContext, Task<IResult>>)SetzeAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Setzt als Superadmin mit Sitzung die Vorgabe „Transkripte erfassen“ der Instanz auf einen absoluten Wert: erfassen ist genau true oder false. " +
                "Die Änderung wirkt sofort für alle Boards ohne eigenen Wert und nicht rückwirkend; ein unveränderter Wert behält Setzer und Zeitpunkt.")
            .BeschreibeKoerper<Transkriptvorgabeeingabe>().Produces<Transkriptvorgabeantwort>()
            .Fehler(400, "anfrage.ungueltig").Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich | herkunft.unzulaessig")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    // Jede Abweisung auf diesem Weg, gleich von welcher Stelle (Anmeldung, Herkunft, Recht, Form), schreibt genau eine Zeile mit Methode und Grund, nie mit Text der Anfrage.
    public static void ProtokolliereAbweisung(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            await weiter(kontext);
            var istVorgabeweg = kontext.Request.Path.Equals(Pfad, StringComparison.OrdinalIgnoreCase);
            if (istVorgabeweg && Abweisung.GrundVon(kontext) is { } grund)
            {
                Log.Information("transkripte.vorgabe-abgewiesen methode={Methode} grund={Grund}", Methodenfeld.Standard(kontext.Request.Method), grund.Replace('.', '-'));
            }
        });
    }

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var stand = await lesen.LiesAsync(kontext.RequestAborted);
        return Antworte(kontext, stand);
    }

    private async Task<IResult> SetzeAsync(HttpContext kontext)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfSetzen = Instanzrecht.DarfTranskriptvorgabeSetzen(benutzer);
        if (!darfSetzen)
        {
            return Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden);
        }

        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, "anfrage.kein-json", StatusCodes.Status415UnsupportedMediaType);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, "anfrage.zu-gross", StatusCodes.Status413PayloadTooLarge);
        }

        var erfassen = LiesErfassen(inhalt);
        if (erfassen is null)
        {
            return Abweisen(kontext, "anfrage.ungueltig", StatusCodes.Status400BadRequest);
        }

        var ausgang = await setzen.SetzeAsync(benutzer, erfassen.Value, kontext.RequestAborted);
        if (ausgang == Transkriptvorgabeausgang.KeinRecht)
        {
            return Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden);
        }

        var stand = await lesen.LiesAsync(kontext.RequestAborted);
        return Antworte(kontext, stand);
    }

    // Genau ein Feld „erfassen“ mit dem JSON-Wert true oder false: Text, Zahl, null, fehlendes oder weiteres Feld und jede andere Form sind ungültig.
    private static bool? LiesErfassen(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var hatGenauEinFeld = dokument.RootElement.EnumerateObject().Count() == 1;
        var hatFeld = dokument.RootElement.TryGetProperty("erfassen", out var feld);
        if (!hatGenauEinFeld || !hatFeld)
        {
            return null;
        }

        return feld.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    private static IResult Antworte(HttpContext kontext, Transkriptvorgabestand stand)
    {
        kontext.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new Transkriptvorgabeantwort(stand.Erfassen, stand.GesetztAm, stand.GesetztVon?.Kuerzel));
    }

    private static IResult Abweisen(HttpContext kontext, string grund, int status) =>
        Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
}

internal sealed record Transkriptvorgabeantwort(bool Erfassen, DateTimeOffset? GesetztAm, string? GesetztVon);

internal sealed record Transkriptvorgabeeingabe([property: JsonRequired] bool Erfassen);
