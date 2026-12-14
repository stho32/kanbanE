using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards.Uebersicht;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Microsoft.AspNetCore.WebUtilities;
using Serilog;

namespace KanbanE.Web.Boards;

internal sealed class Uebersichtsendpunkt(BoardUebersichtLesen lesen)
{
    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, Task<IResult>> lies = LiesAsync;
        app.MapGet("/api/board-uebersicht", lies).Wirkung(Wirkungen.Sichtbare).Beschreibe("Liest eigene Boards mit Rolle, Kartenzahl, Nummernkreis und letzter Nutzung.")
            .Abfrage("zustand", "aktiv (Vorgabe) oder archiviert. Nur selbst verwaltete archivierte Boards sind sichtbar.")
            .Abfrage("sortierung", "zuletzt (Vorgabe) oder titel. Nicht zusammen mit einem nicht leeren Suchtext verwenden.")
            .Abfrage("q", "Titel oder Adresse, höchstens 100 Codepunkte ohne Steuerzeichen.")
            .Abfragezahl("seite", "Seitennummer ab 1 (Vorgabe 1).")
            .Abfragezahl("proSeite", "1 bis 50 Boards je Seite (Vorgabe 25).")
            .Produces<Uebersichtsantwort>()
            .Fehler(400, "lesen.zustand-ungueltig | lesen.sortierung-ungueltig | lesen.seite-ungueltig | lesen.pro-seite-ungueltig | lesen.suche-ungueltig | lesen.sortierung-mit-suche");
    }

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var werte = Abfrage(kontext.Request.QueryString);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, Wert("zustand"), Wert("sortierung"), Wert("seite"),
            Wert("proSeite"), Wert("q"), kontext.RequestAborted);
        return ergebnis switch
        {
            Boarduebersichtergebnis.Gefunden seite => Antworte(benutzer.Id, seite),
            Boarduebersichtergebnis.FalscheLeseform fehler => Boardleseendpunkt.FalscheLeseform(kontext, fehler.Grund),
            Boarduebersichtergebnis.SitzungErforderlich => Results.Json(Abweisung.Merke(kontext, "anmeldung.sitzung-erforderlich"), statusCode: 403),
            _ => throw new InvalidOperationException("Unbekanntes Ergebnis der Boardübersicht.")
        };

        Abfragewert Wert(string name) => werte.GetValueOrDefault(name, new Abfragewert(null, false));
    }

    // Request.Query würde proSeite und ProSeite schon vor der Prüfung zusammenführen.
    private static Dictionary<string, Abfragewert> Abfrage(QueryString query)
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal);
        foreach (var paar in new QueryStringEnumerable(query.Value))
        {
            var name = paar.DecodeName().ToString();
            if (!werte.TryAdd(name, new(paar.DecodeValue().ToString(), false)))
            {
                werte[name] = new(null, true);
            }
        }
        return werte;
    }

    private static IResult Antworte(int benutzerId, Boarduebersichtergebnis.Gefunden seite)
    {
        var form = seite.Form;
        Log.Information("boards.uebersicht benutzerId={BenutzerId} zustand={Zustand} seite={Seite} proSeite={ProSeite} zeilen={Zeilen} suche_laenge={suche_laenge}",
            benutzerId, form.Zustand, form.Seite, form.ProSeite, seite.Boards.Count, form.Suchlaenge);
        return Results.Ok(Uebersichtsantwort.Aus(seite));
    }
}
