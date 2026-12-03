using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Info;
using KanbanE.BL.Boards.Strom;
using KanbanE.BL.Ereignisse;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Strom;

internal sealed class EreignisstromEndpunkt(BoardInfoLesen info, Sitzung sitzung, BoardstromAbonnieren abonnieren,
    CancellationToken programmstopp, TimeSpan herzschlagabstand)
{
    public const string Route = "/api/ereignisse";
    private readonly Stromplaetze _plaetze = new();

    public void Bilde(IEndpointRouteBuilder app)
    {
        Delegate oeffneStrom = OeffneAsync;
        app.MapGet(Route, oeffneStrom)
            .Beschreibe("Liest Weckrufe für ein sichtbares Board als Ereignisstrom (text/event-stream); jede Meldung nennt Art, Nummer und Zeit.")
            .Abfrage("board", "Adresse des Boards; genau einmal erforderlich.")
            .Produces<string>(200, "text/event-stream")
            .Fehler(400, "board.ungueltig").Fehler(403, "herkunft.unzulaessig").Fehler(404, "board.nicht-gefunden").Fehler(503, "strom.zu-viele");
    }

    private async Task OeffneAsync(HttpContext kontext)
    {
        var hatBoard = kontext.Request.Query.TryGetValue("board", out var boards) && boards.Count == 1;
        var slug = boards.ToString();
        if (!hatBoard || string.IsNullOrEmpty(slug) || kontext.Request.Query.ContainsKey("board[]"))
        {
            await WeiseAbAsync(kontext, 400, "board.ungueltig");
            return;
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        using var abo = await abonnieren.AbonniereAsync(benutzer, slug, kontext.RequestAborted);
        if (abo is null)
        {
            await WeiseAbAsync(kontext, 404, "board.nicht-gefunden");
            return;
        }

        var id = abo.BoardId;
        if (!_plaetze.Belege(benutzer.Id, out var offen))
        {
            Log.Information("strom.abgewiesen boardId={BoardId} grund={Grund} offen={Offen}", id, "strom.zu-viele", offen);
            kontext.Response.Headers.RetryAfter = "2";
            await WeiseAbAsync(kontext, 503, "strom.zu-viele");
            return;
        }

        string grund;
        try
        {
            Log.Information("strom.geoeffnet boardId={BoardId} benutzerId={BenutzerId} offen={Offen}", id, benutzer.Id, offen);
            grund = await SchreibeBisZumEndeAsync(kontext, abo, benutzer, slug, id);
        }
        finally
        {
            _plaetze.Gib(benutzer.Id);
        }

        // Erst nach dem Freigeben: wer die Zeile liest, findet den Platz frei.
        Log.Information("strom.beendet boardId={BoardId} grund={Grund}", id, grund);
    }

    private async Task<string> SchreibeBisZumEndeAsync(HttpContext kontext, Ereignisverteiler.Abo abo, AngemeldeterBenutzer benutzer,
        string slug, int boardId)
    {
        var ueberlauf = abo.IstUebergelaufen;
        using var ende = CancellationTokenSource.CreateLinkedTokenSource(kontext.RequestAborted, programmstopp, ueberlauf);
        var ct = ende.Token;
        try
        {
            kontext.Response.ContentType = "text/event-stream";
            await SchreibeRahmenAsync(kontext.Response, "retry: 2000\n\n", ct);
            return await SchreibeMeldungenAsync(kontext.Response, abo, benutzer, slug, boardId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            if (programmstopp.IsCancellationRequested)
            {
                return "stopp";
            }

            if (ueberlauf.IsCancellationRequested)
            {
                return "ueberlauf";
            }

            return "abgebrochen";
        }
    }

    private async Task<string> SchreibeMeldungenAsync(HttpResponse antwort, Ereignisverteiler.Abo abo, AngemeldeterBenutzer benutzer,
        string slug, int boardId, CancellationToken ct)
    {
        using var takt = new PeriodicTimer(herzschlagabstand);
        var herzschlag = takt.WaitForNextTickAsync(ct).AsTask();
        var bereit = abo.Meldungen.WaitToReadAsync(ct).AsTask();
        while (true)
        {
            await Task.WhenAny(herzschlag, bereit);
            ct.ThrowIfCancellationRequested();
            if (herzschlag.IsCompleted)
            {
                var grund = await PruefeHerzschlagAsync(benutzer, slug, boardId, ct);
                if (grund is not null)
                {
                    await SchreibeSchlussrahmenAsync(antwort, grund, ct);
                    return grund;
                }

                await SchreibeRahmenAsync(antwort, ": herzschlag\n\n", ct);
                herzschlag = takt.WaitForNextTickAsync(ct).AsTask();
            }

            if (bereit.IsCompleted)
            {
                if (!await bereit)
                {
                    return "abgebrochen";
                }

                if (abo.Meldungen.TryRead(out var ereignis))
                {
                    var grund = await PruefeBeiRechteereignisAsync(ereignis, benutzer, slug, boardId, ct);
                    if (grund is not null)
                    {
                        await SchreibeSchlussrahmenAsync(antwort, grund, ct);
                        return grund;
                    }

                    var rahmen = BildeMeldung(ereignis, slug);
                    if (rahmen is not null)
                    {
                        await SchreibeRahmenAsync(antwort, rahmen, ct);
                    }
                }

                bereit = abo.Meldungen.WaitToReadAsync(ct).AsTask();
            }
        }
    }

    private async Task<string?> PruefeBeiRechteereignisAsync(GeschriebenesEreignis ereignis, AngemeldeterBenutzer benutzer, string slug,
        int boardId, CancellationToken ct)
    {
        var betrifftRechte = BoardstromAbonnieren.VerlangtSichtbarkeitspruefung(ereignis);
        if (!betrifftRechte)
        {
            return null;
        }

        return await PruefeHerzschlagAsync(benutzer, slug, boardId, ct);
    }

    private async Task<string?> PruefeHerzschlagAsync(AngemeldeterBenutzer benutzer, string slug, int boardId, CancellationToken ct)
    {
        var frisch = await sitzung.PruefeOhneVermerkAsync(benutzer.IdHash, ct);
        if (frisch is null || frisch.Id != benutzer.Id)
        {
            return "sitzung";
        }

        // Tiefenverteidigung (ADR-0045): die Pflicht wird nur zusammen mit dem Löschen aller Sitzungen gesetzt;
        // liest der Herzschlag sie trotzdem, endet der Strom ohne weitere Abfrage.
        if (frisch.MussPasswortAendern)
        {
            return "passwortpflicht";
        }

        var sichtbar = await info.SichtbareBoardIdAsync(frisch, slug, ct);
        if (sichtbar != boardId)
        {
            return "recht";
        }

        return null;
    }

    private static string? BildeMeldung(GeschriebenesEreignis ereignis, string slug)
    {
        var art = ereignis.Art;
        var istBekannt = art is "info.geaendert" or "board.angelegt" or "aufgabe.angelegt" or "aufgabe.bewegt" or "aufgabe.umgeordnet"
            or "recht.gewaehrt" or "recht.geaendert" or "recht.entzogen" or "aufgabe.geaendert" or "aufgabe.kommentiert";
        if (!istBekannt)
        {
            return null;
        }

        var daten = JsonSerializer.Serialize(new { id = ereignis.Nr, art, board = slug, zeit = ereignis.Zeitpunkt });
        var nenntDieAufgabe = art is "aufgabe.geaendert" or "aufgabe.kommentiert" && ereignis.AufgabeId is not null;
        if (nenntDieAufgabe)
        {
            // Nur die Kennung: das Fenster liest selbst nach, was sich geändert hat (Angriffsmatrix I0102 F3).
            daten = JsonSerializer.Serialize(new { id = ereignis.Nr, art, board = slug, zeit = ereignis.Zeitpunkt, aufgabe = ereignis.AufgabeId!.Value.ToString("D") });
        }
        return FormattableString.Invariant($"id: {ereignis.Nr}\nevent: {art}\ndata: {daten}\n\n");
    }

    // Der Schlussrahmen verrät nichts über das Board; die Oberfläche zeigt danach „Zugriff verloren“.
    private static async Task SchreibeSchlussrahmenAsync(HttpResponse antwort, string grund, CancellationToken ct)
    {
        var zugriffIstWeg = grund == "recht";
        if (zugriffIstWeg)
        {
            await SchreibeRahmenAsync(antwort, "event: zugriff.beendet\ndata: {\"grund\":\"recht\"}\n\n", ct);
        }
    }

    private static async Task SchreibeRahmenAsync(HttpResponse antwort, string rahmen, CancellationToken ct)
    {
        await antwort.WriteAsync(rahmen, ct);
        await antwort.Body.FlushAsync(ct);
    }

    private static Task WeiseAbAsync(HttpContext kontext, int status, string grund) =>
        Results.Json(Abweisung.Merke(kontext, grund), statusCode: status).ExecuteAsync(kontext);
}
