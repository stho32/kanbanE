using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00153): PATCH /api/aufgaben ändert die Felder von 1 bis 5000 Aufgaben in einer Transaktion. Reihenfolge nach ADR-0098 Entscheidung 4: 401 (Pflicht der
// Anmeldung), 415, 413 (vor dem Lesen, mit der Angabe des Clients und beim Lesen), Mindestrate, dann der Interactor mit UTF-8, Zählung und Form. Das Protokoll nennt Art,
// Zahlen und Index, nie einen Wert aus dem Körper.
internal static class Aufgabensammelendpunkt
{
    private const string Pfad = "/api/aufgaben";

    public static void Bilde(IEndpointRouteBuilder app, AufgabenGesammeltAendern aendern)
    {
        Func<HttpContext, Task<IResult>> aendereAufgaben = kontext => AendereAsync(kontext, aendern);
        app.MapPatch(Pfad, aendereAufgaben).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey()
            .Beschreibe("Ändert Felder von 1 bis 5000 Aufgaben in einer Transaktion: alles oder nichts, je Eintrag wie der Einzelweg. Fehler tragen den Index des Eintrags.")
            .BeschreibeKoerper<Sammeleingabe>().Produces<Sammelantwort>()
            .FehlerMitEintrag(400, "sammel.doppelt | aufgabe.ungueltig | beschreibung.ungueltig | beschreibung.zu-lang | version.ungueltig | titel.ungueltig | klasse.unbekannt "
                + "| labels.ungueltig | faellig.ungueltig", "sammel.leer | sammel.zu-gross | anfrage.ungueltig")
            .FehlerMitEintrag(403, "recht.fehlt").FehlerMitEintrag(404, "aufgabe.nicht-gefunden").FehlerMitEintrag(409, "aufgabe.veraltet", "sammel.konflikt")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, AufgabenGesammeltAendern aendern)
    {
        var (bytes, abweisung) = await Sammelendpunktshilfen.LiesKoerperAsync(kontext);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, bytes!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Sammelaenderungsergebnis ergebnis) => ergebnis switch
    {
        Sammelaenderungsergebnis.Geaendert geaendert => AntworteGeschrieben(kontext, benutzer, geaendert.Zeilen, "geaendert"),
        Sammelaenderungsergebnis.Unveraendert unveraendert => AntworteGeschrieben(kontext, benutzer, unveraendert.Zeilen, "unveraendert"),
        Sammelaenderungsergebnis.AnfrageUngueltig => WeiseAb(kontext, 400, "anfrage.ungueltig"),
        Sammelaenderungsergebnis.ZuViele => WeiseAb(kontext, 400, "sammel.zu-gross"),
        Sammelaenderungsergebnis.Leer => WeiseAb(kontext, 400, "sammel.leer"),
        Sammelaenderungsergebnis.Doppelt doppelt => WeiseAb(kontext, 400, "sammel.doppelt", doppelt.Eintrag),
        Sammelaenderungsergebnis.EintragUngueltig ungueltig => WeiseAb(kontext, 400, ungueltig.Code, ungueltig.Eintrag),
        Sammelaenderungsergebnis.KlasseUnbekannt unbekannt => WeiseAb(kontext, 400, "klasse.unbekannt", unbekannt.Eintrag),
        Sammelaenderungsergebnis.EintragNichtGefunden fehlt => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden", fehlt.Eintrag),
        Sammelaenderungsergebnis.EintragOhneRecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Eintrag),
        Sammelaenderungsergebnis.EintragVeraltet veraltet => WeiseAb(kontext, 409, "aufgabe.veraltet", veraltet.Eintrag),
        Sammelaenderungsergebnis.Konflikt => WeiseAb(kontext, 409, "sammel.konflikt"),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern vieler Aufgaben.")
    };

    private static IResult AntworteGeschrieben(HttpContext kontext, AngemeldeterBenutzer benutzer, IReadOnlyList<Sammelzeile> zeilen, string art)
    {
        var geaendert = zeilen.Count(zeile => zeile.Geaendert);
        Log.Information("sammel.geschrieben art={Art} eintraege={Eintraege} geaendert={Geaendert} benutzerId={BenutzerId}", art, zeilen.Count, geaendert, benutzer.Id);
        kontext.Response.Headers.CacheControl = "no-store";
        var aufgaben = zeilen.Select(zeile => new Sammelantwortzeile(zeile.Aufgabe.ToString("D"), zeile.Version, zeile.Geaendert)).ToList();
        return Results.Json(new Sammelantwort(aufgaben));
    }

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? eintrag = null) => Sammelendpunktshilfen.WeiseAb(kontext, status, grund, eintrag);

    private sealed record Sammeleingabe(Sammeleintragseingabe[] Aenderungen);

    private sealed record Sammeleintragseingabe(Guid Aufgabe, int? Version = null, string? Titel = null, string? Beschreibung = null, string? Klasse = null,
        string[]? Labels = null, string? Faellig = null);

    private sealed record Sammelantwort([property: System.Text.Json.Serialization.JsonPropertyName("aufgaben")] IReadOnlyList<Sammelantwortzeile> Aufgaben);

    private sealed record Sammelantwortzeile(string Aufgabe, int Version, bool Geaendert);
}
