using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Ablage;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Protokoll;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Ablage;

internal static class Ablageverwaltungsendpunkt
{
    internal const string Pfad = "/api/ablage";

    internal static void Bilde(IEndpointRouteBuilder app, Ablageordner ablage)
    {
        Func<HttpContext, Task<IResult>> lesen = kontext => LiesAsync(kontext, ablage);
        app.MapGet(Pfad, lesen).Wirkung(Wirkungen.Instanz).NurVonEigenerHerkunft()
            .Beschreibe("Nennt den aktuellen Ablageordner mit Zustand, Festlegung und früheren Ordnern. Nur der Superadmin mit Sitzung.")
            .Produces<Ablageantwort>()
            .Fehler(403, "recht.fehlt | herkunft.unzulaessig")
            .Fehler(409, "einrichtung.ablage-fehlt");

        Func<HttpContext, Task<IResult>> aendern = kontext => AendereAsync(kontext, ablage);
        app.MapPut(Pfad, aendern).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Stellt den Ablageordner auf einen anderen vorhandenen Ordner um. Dateien bleiben, wo sie liegen. Nur der Superadmin mit Sitzung.")
            .BeschreibeKoerper<Ablageaenderung>().Produces<Ablageantwort>()
            .Fehler(400, "anfrage.ungueltig | ablage.pfad-ungueltig | ablage.nicht-erlaubt | ablage.nicht-vorhanden | ablage.kein-ordner | ablage.nicht-schreibbar | ablage.ineinander")
            .Fehler(403, "recht.fehlt")
            .Fehler(409, "ablage.unveraendert | ablage.inzwischen-geaendert | ablage.zu-viele")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    internal static void ProtokolliereAbweisung(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            await weiter(kontext);
            var istAblageweg = kontext.Request.Path.Equals(Pfad, StringComparison.OrdinalIgnoreCase);
            if (istAblageweg && Abweisung.GrundVon(kontext) is { } grund)
            {
                Log.Information("ablage.abgewiesen methode={Methode} grund={Grund}", Methodenfeld.Standard(kontext.Request.Method), grund.Replace('.', '-'));
            }
        });
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, Ablageordner ablage)
    {
        var abfrage = await ablage.LiesAuskunftAsync(Anmeldepflicht.BenutzerAus(kontext), kontext.RequestAborted);
        return abfrage.Ausgang switch
        {
            Ablageabfrageausgang.Gelesen => Results.Ok(Ablageantwort.Aus(abfrage.Auskunft!)),
            Ablageabfrageausgang.RechtFehlt => Fehler(kontext, "recht.fehlt", 403),
            Ablageabfrageausgang.NichtFestgelegt => Fehler(kontext, "einrichtung.ablage-fehlt", 409),
            _ => throw new ArgumentOutOfRangeException(nameof(kontext))
        };
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, Ablageordner ablage)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Instanzrecht.DarfAblageFestlegen(benutzer))
        {
            return Fehler(kontext, "recht.fehlt", 403);
        }
        if (!Jsonanfrage.IstJson(kontext.Request.ContentType))
        {
            return Fehler(kontext, "anfrage.kein-json", 415);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Fehler(kontext, "anfrage.zu-gross", 413);
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        var bisher = Ganzzahlfeld(dokument, "bisher");
        string? pfad = null;
        if (dokument is not null)
        {
            pfad = Jsonanfrage.Textfeld(dokument, "pfad");
        }
        if (bisher is null || pfad is null)
        {
            return Fehler(kontext, "anfrage.ungueltig", 400);
        }

        var ergebnis = await ablage.AendernAsync(benutzer, bisher.Value, pfad, kontext.RequestAborted);
        if (ergebnis.AblageId is { } neueId)
        {
            Log.Information("ablage.geaendert von={Von} nach={Nach} ordner={Ordner}", bisher.Value, neueId, ergebnis.Pfad);
            return await LiesAsync(kontext, ablage);
        }

        return BeantworteAbweisung(kontext, ergebnis.Ausgang);
    }

    private static int? Ganzzahlfeld(JsonDocument? dokument, string name)
    {
        var hatZahl = dokument is not null && dokument.RootElement.TryGetProperty(name, out var feld) && feld.ValueKind == JsonValueKind.Number;
        if (!hatZahl)
        {
            return null;
        }

        var istGanzzahl = dokument!.RootElement.GetProperty(name).TryGetInt32(out var wert);
        if (!istGanzzahl)
        {
            return null;
        }

        var istPositiv = wert >= 1;
        if (!istPositiv)
        {
            return null;
        }

        return wert;
    }

    private static IResult BeantworteAbweisung(HttpContext kontext, Ablageausgang ausgang) => ausgang switch
    {
        Ablageausgang.RechtFehlt => Fehler(kontext, "recht.fehlt", 403),
        Ablageausgang.PfadUngueltig => Fehler(kontext, "ablage.pfad-ungueltig", 400),
        Ablageausgang.NichtErlaubt => Fehler(kontext, "ablage.nicht-erlaubt", 400),
        Ablageausgang.NichtVorhanden => Fehler(kontext, "ablage.nicht-vorhanden", 400),
        Ablageausgang.KeinOrdner => Fehler(kontext, "ablage.kein-ordner", 400),
        Ablageausgang.NichtSchreibbar => Fehler(kontext, "ablage.nicht-schreibbar", 400),
        Ablageausgang.Ineinander => Fehler(kontext, "ablage.ineinander", 400),
        Ablageausgang.Unveraendert => Fehler(kontext, "ablage.unveraendert", 409),
        Ablageausgang.InzwischenGeaendert => Fehler(kontext, "ablage.inzwischen-geaendert", 409),
        Ablageausgang.ZuViele => Fehler(kontext, "ablage.zu-viele", 409),
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, null)
    };

    private static IResult Fehler(HttpContext kontext, string code, int status) =>
        Results.Json(Abweisung.Merke(kontext, code), statusCode: status);

    private sealed record Ablageaenderung([property: JsonRequired] int Bisher, [property: JsonRequired] string Pfad);
}
