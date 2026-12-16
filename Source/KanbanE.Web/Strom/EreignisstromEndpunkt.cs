using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Info;
using KanbanE.BL.Boards.Strom;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Flut;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Strom;

internal sealed class EreignisstromEndpunkt(BoardInfoLesen info, Ausweispruefung ausweis, BoardstromAbonnieren abonnieren,
    Stromplaetze plaetze, CancellationToken programmstopp, TimeSpan herzschlagabstand)
{
    public const string Route = "/api/ereignisse";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Delegate oeffneStrom = OeffneAsync;
        app.MapGet(Route, oeffneStrom).Wirkung(Wirkungen.BoardLesen)
            .Beschreibe(Strommeldung.Beschreibung() + " Mit Sitzung oder mit einem API-Key im Kopf Authorization: Bearer; ein widerrufener Key beendet den Strom "
                + "kurz nach dem Widerruf.")
            .Abfrage("board", "Adresse des Boards; genau einmal erforderlich.")
            .Produces<string>(200, "text/event-stream")
            .Fehler(400, "board.ungueltig").Fehler(401, "anmeldung.erforderlich")
            .Fehler(403, "herkunft.unzulaessig | passwort.wechsel-erforderlich").Fehler(404, "board.nicht-gefunden").Fehler(503, "strom.zu-viele")
            .AuchMitKey();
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
        if (!plaetze.Belege(benutzer.Id, benutzer.Zugang, out var offen))
        {
            Log.Information("strom.abgewiesen boardId={BoardId} grund={Grund} zugang={Zugang} offen={Offen}", id, Flutgruende.ZuVieleStroeme,
                Anmeldepflicht.Zugangstext(benutzer.Zugang), offen);
            kontext.Response.Headers.RetryAfter = "2";
            await WeiseAbAsync(kontext, 503, Flutgruende.ZuVieleStroeme);
            return;
        }

        string grund;
        try
        {
            ProtokolliereGeoeffnet(id, benutzer, offen);
            grund = await SchreibeBisZumEndeAsync(kontext, abo, benutzer, slug, id);
        }
        finally
        {
            plaetze.Gib(benutzer.Id, benutzer.Zugang);
        }

        // Erst nach dem Freigeben: wer die Zeile liest, findet den Platz frei.
        ProtokolliereBeendet(id, benutzer, grund);
    }

    // Nur Kennungen und Zahlen: weder der Schlüssel noch sein Name noch der Kopf kommen ins Protokoll (R00107 K13).
    private static void ProtokolliereGeoeffnet(int boardId, AngemeldeterBenutzer benutzer, int offen)
    {
        var zugang = Anmeldepflicht.Zugangstext(benutzer.Zugang);
        if (benutzer.KeyId is { } keyId)
        {
            Log.Information("strom.geoeffnet boardId={BoardId} benutzerId={BenutzerId} offen={Offen} zugang={Zugang} keyId={KeyId}",
                boardId, benutzer.Id, offen, zugang, keyId);
            return;
        }

        Log.Information("strom.geoeffnet boardId={BoardId} benutzerId={BenutzerId} offen={Offen} zugang={Zugang}", boardId, benutzer.Id, offen, zugang);
    }

    private static void ProtokolliereBeendet(int boardId, AngemeldeterBenutzer benutzer, string grund)
    {
        var zugang = Anmeldepflicht.Zugangstext(benutzer.Zugang);
        if (benutzer.KeyId is { } keyId)
        {
            Log.Information("strom.beendet boardId={BoardId} grund={Grund} zugang={Zugang} keyId={KeyId}", boardId, grund, zugang, keyId);
            return;
        }

        Log.Information("strom.beendet boardId={BoardId} grund={Grund} zugang={Zugang}", boardId, grund, zugang);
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
                        var ohneGrund = BoardstromAbonnieren.KannBoardVerbergen(ereignis);
                        await SchreibeSchlussrahmenAsync(antwort, grund, ct, ohneGrund);
                        return grund;
                    }

                    await MeldeSichtbaresEreignisAsync(antwort, ereignis, slug, ct);
                }

                bereit = abo.Meldungen.WaitToReadAsync(ct).AsTask();
            }
        }
    }

    private static async Task MeldeSichtbaresEreignisAsync(HttpResponse antwort, GeschriebenesEreignis ereignis, string slug, CancellationToken ct)
    {
        if (BoardstromAbonnieren.KannBoardVerbergen(ereignis))
        {
            return;
        }

        var rahmen = Strommeldung.Bilde(ereignis, slug);
        if (rahmen is not null)
        {
            await SchreibeRahmenAsync(antwort, rahmen, ct);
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

    // Reihenfolge der Prüfung (ADR-0068): Ausweis, dann Passwortpflicht, dann Sichtbarkeit; ein Schlussrahmen nur bei lebendem Ausweis.
    private async Task<string?> PruefeHerzschlagAsync(AngemeldeterBenutzer benutzer, string slug, int boardId, CancellationToken ct)
    {
        var stand = await ausweis.PruefeOhneVermerkAsync(benutzer, ct);
        var frisch = stand.Benutzer;
        if (frisch is null)
        {
            return stand.Verlustgrund;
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

    // Der Schlussrahmen verrät nichts über das Board; die Oberfläche zeigt danach „Zugriff verloren“.
    private static async Task SchreibeSchlussrahmenAsync(HttpResponse antwort, string grund, CancellationToken ct, bool ohneGrund = false)
    {
        var zugriffIstWeg = grund == "recht";
        if (zugriffIstWeg)
        {
            var rahmen = "event: zugriff.beendet\ndata: {\"grund\":\"recht\"}\n\n";
            if (ohneGrund)
            {
                rahmen = "event: zugriff.beendet\ndata: {}\n\n";
            }

            await SchreibeRahmenAsync(antwort, rahmen, ct);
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
