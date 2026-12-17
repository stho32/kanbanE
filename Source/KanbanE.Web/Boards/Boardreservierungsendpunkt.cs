using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter der Liste der Reservierungen eines Boards (R00165 F0151, A00177, ADR-0119): ein Leseweg mit Wirkung board-lesen, mit Sitzung oder Key, ohne Körper. Wer das Board sieht, sieht alle
// seine lebenden Reservierungen (eingeladen und Agenten eingeschlossen); wer es nicht sieht, bekommt dieselbe 404 wie für ein unbekanntes. Das Protokoll nennt nur Kennungen und Zahlen,
// nie Namen, Titel oder Kennungen der Instanzen (Leitplanke 11); Abweisungen der Form nennen nur den festen Grund.
internal static class Boardreservierungsendpunkt
{
    private const string Pfad = "/api/boards/{slug}/reservierungen";

    public static void Bilde(IEndpointRouteBuilder app, BoardReservierungenLesen lesen)
    {
        Func<HttpContext, string, Task<IResult>> liesListe = (kontext, slug) => LiesAsync(kontext, slug, lesen);
        app.MapGet(Pfad, liesListe).Wirkung(Wirkungen.BoardLesen).AuchMitKey()
            .Beschreibe("Liest die lebenden Reservierungen des sichtbaren Boards, älteste zuerst, mit Person, Instanz, Beginn und Ablauf.")
            .Abfrage("nach", "Optionaler Cursor aus „weiter“ einer vorigen Seite.")
            .Abfragezahl("limit", "1 bis 100 Zeilen je Seite (Vorgabe 50).")
            .Produces<Boardreservierungsantwort>().Fehler(400, "lesen.limit-ungueltig | lesen.cursor-ungueltig").Fehler(404, "board.nicht-gefunden");
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string slug, BoardReservierungenLesen lesen)
    {
        var abfrage = kontext.Request.Query;
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, slug, Abfragewert.Aus(abfrage["nach"]), Abfragewert.Aus(abfrage["limit"]), kontext.RequestAborted);
        switch (ergebnis)
        {
            case Boardreservierungsergebnis.Gefunden gefunden:
                Log.Information("reservierungen.gelesen benutzerId={BenutzerId} boardId={BoardId} zeilen={Zeilen}", benutzer.Id, gefunden.BoardId, gefunden.Zeilen.Count);
                return Results.Ok(Boardreservierungsantwort.Aus(gefunden));
            case Boardreservierungsergebnis.NichtGefunden:
                return Boardleseendpunkt.AntworteNichtGefunden(kontext, "reservierungen");
            case Boardreservierungsergebnis.FalscheLeseform ungueltig:
                return Boardleseendpunkt.FalscheLeseform(kontext, ungueltig.Grund);
            default:
                throw new InvalidOperationException("Der Ausgang des Lesens der Reservierungen eines Boards ist unbekannt.");
        }
    }
}
