using System.Text.Json.Serialization;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Lesen nur mit Sitzung (ADR-0046, PO 2026-12-02: kein .AuchMitKey() zum Lesen); Setzen und Entziehen mit Sitzung oder Key als eigene Person, nie als Agent (ADR-0101, I0046, PO #46 (1)).
internal sealed class Rechteendpunkt(RechteLesen lesen, RechtSetzen setzen, RechtEntziehen entziehen)
{
    public const string Route = "/api/boards/{slug}/rechte";
    public const string Einzelroute = Route + "/{kuerzel}";
    private const int HoechstgroesseInByte = 1024;
    private const string KeinRecht = "recht.fehlt";
    private const string BoardNichtGefunden = "board.nicht-gefunden";
    private const string ZielUnbekannt = "benutzer.unbekannt";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Route, LiesAsync).Wirkung(Wirkungen.BoardLesenAlsAdministrator)
            .Beschreibe("Listet als Administrator des Boards die Berechtigten mit Stufe und Zeitpunkt seit dieser Stufe; Administratoren zuerst.")
            .Produces<Rechtelistenantwort>().Fehler(403, KeinRecht).Fehler(404, BoardNichtGefunden);
        app.MapPut(Einzelroute, SetzeAsync).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Gibt als Administrator des Boards einem Benutzer eine Stufe oder ändert sie; eine gleiche Stufe ändert nichts.")
            .BeschreibeKoerper<Stufenangabe>().Produces<Rechtantwort>()
            .Fehler(400, "anfrage.ungueltig | stufe.ungueltig").Fehler(403, KeinRecht).Fehler(404, BoardNichtGefunden + " | " + ZielUnbekannt)
            .Fehler(409, "recht.superadmin | recht.letzter-administrator")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapDelete(Einzelroute, EntzieheAsync).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Entzieht als Administrator des Boards einem Benutzer das Recht; ohne Recht bleibt es still.")
            .Produces(204).Fehler(403, KeinRecht).Fehler(404, BoardNichtGefunden + " | " + ZielUnbekannt)
            .Fehler(409, "recht.superadmin | recht.letzter-administrator");
    }

    private async Task<IResult> LiesAsync(HttpContext kontext, string slug)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(aufrufer, slug, kontext.RequestAborted);
        return ergebnis switch
        {
            Leseergebnis.Liste liste => Results.Ok(Antwort(liste)),
            Leseergebnis.BoardUnbekannt => BoardUnbekannt(kontext),
            Leseergebnis.NichtVerwaltet keinRecht => WeiseAb(kontext, 403, KeinRecht, "kein-recht", keinRecht.BoardId),
            _ => throw new InvalidOperationException("Unbekannter Ausgang beim Lesen der Rechte.")
        };
    }

    private async Task<IResult> SetzeAsync(HttpContext kontext, string slug, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await setzen.AusfuehrenAsync(aufrufer, slug, kuerzel, ct => LiesKoerperAsync(kontext, ct), kontext.RequestAborted);
        return ergebnis switch
        {
            Rechtergebnis.RechtGesetzt gesetzt => Gesetzt(gesetzt),
            Rechtergebnis.BoardUnbekannt => BoardUnbekannt(kontext),
            Rechtergebnis.NichtVerwaltet abgewiesen => WeiseAb(kontext, 403, KeinRecht, "kein-recht", abgewiesen.BoardId),
            Rechtergebnis.KoerperUngueltig ungueltig => WeiseKoerperAb(kontext, ungueltig),
            Rechtergebnis.ZielUnbekannt abgewiesen => WeiseAb(kontext, 404, ZielUnbekannt, "unbekannt", abgewiesen.BoardId),
            Rechtergebnis.ZielSuperadmin abgewiesen => WeiseAb(kontext, 409, "recht.superadmin", "superadmin", abgewiesen.BoardId),
            Rechtergebnis.LetzterAdministrator abgewiesen =>
                WeiseAb(kontext, 409, "recht.letzter-administrator", "letzter-administrator", abgewiesen.BoardId),
            _ => throw new InvalidOperationException("Unbekannter Ausgang beim Setzen eines Rechts.")
        };
    }

    private async Task<IResult> EntzieheAsync(HttpContext kontext, string slug, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await entziehen.AusfuehrenAsync(aufrufer, slug, kuerzel, kontext.RequestAborted);
        return ergebnis switch
        {
            Entzugsergebnis.Entzogen entzogen => Entzogen(entzogen),
            Entzugsergebnis.NichtVorhanden => Results.NoContent(),
            Entzugsergebnis.BoardUnbekannt => BoardUnbekannt(kontext),
            Entzugsergebnis.NichtVerwaltet abgewiesen => WeiseAb(kontext, 403, KeinRecht, "kein-recht", abgewiesen.BoardId),
            Entzugsergebnis.ZielUnbekannt abgewiesen => WeiseAb(kontext, 404, ZielUnbekannt, "unbekannt", abgewiesen.BoardId),
            Entzugsergebnis.ZielSuperadmin abgewiesen => WeiseAb(kontext, 409, "recht.superadmin", "superadmin", abgewiesen.BoardId),
            Entzugsergebnis.LetzterAdministrator abgewiesen =>
                WeiseAb(kontext, 409, "recht.letzter-administrator", "letzter-administrator", abgewiesen.BoardId),
            _ => throw new InvalidOperationException("Unbekannter Ausgang beim Entziehen eines Rechts.")
        };
    }

    private static async Task<Rohkoerper> LiesKoerperAsync(HttpContext kontext, CancellationToken ct)
    {
        var anfrage = kontext.Request;
        var istJson = Jsonanfrage.IstJson(anfrage.ContentType);
        if (!istJson)
        {
            return new Rohkoerper.KoerperAbgewiesen("anfrage.kein-json");
        }

        try
        {
            var bytes = await Jsonanfrage.LiesBegrenztAsync(anfrage, ct, HoechstgroesseInByte);
            if (bytes is null)
            {
                return new Rohkoerper.KoerperAbgewiesen("anfrage.zu-gross");
            }

            var istText = Jsonanfrage.IstTextgueltig(bytes);
            if (!istText)
            {
                return new Rohkoerper.KoerperAbgewiesen("anfrage.ungueltig");
            }

            return new Rohkoerper.KoerperGelesen(bytes);
        }
        catch (Koerperlesefehler fehler) when (fehler.Art == Lesefehlerart.ZuLangsam)
        {
            return new Rohkoerper.KoerperAbgewiesen("anfrage.zu-langsam");
        }
        catch (Koerperlesefehler fehler) when (fehler.Art == Lesefehlerart.Ungueltig)
        {
            return new Rohkoerper.KoerperAbgewiesen("anfrage.ungueltig");
        }
    }

    private static Rechtelistenantwort Antwort(Leseergebnis.Liste liste)
    {
        var rechte = new List<Rechtelistenantwort.Recht>(liste.Rechte.Eintragsanzahl);
        foreach (var eintrag in liste.Rechte)
        {
            rechte.Add(new Rechtelistenantwort.Recht(eintrag.Kuerzel, eintrag.Name, Stufenregel.Wort(eintrag.Stufe), eintrag.Seit, eintrag.Ich));
        }

        return new Rechtelistenantwort(liste.Slug, rechte.AsReadOnly());
    }

    private static IResult Gesetzt(Rechtergebnis.RechtGesetzt gesetzt)
    {
        var eintrag = gesetzt.Eintrag;
        var wurdeVergeben = gesetzt.WurdeGeaendert && gesetzt.Vorher is null;
        if (wurdeVergeben)
        {
            Log.Information("recht.gewaehrt boardId={BoardId} benutzerId={BenutzerId} boardstufe={Boardstufe}",
                gesetzt.BoardId, eintrag.BenutzerId, Stufenregel.Wort(eintrag.Stufe));
        }

        var wurdeGeaendert = gesetzt.WurdeGeaendert && gesetzt.Vorher is not null;
        if (wurdeGeaendert)
        {
            Log.Information("recht.geaendert boardId={BoardId} benutzerId={BenutzerId} boardstufe={Boardstufe}",
                gesetzt.BoardId, eintrag.BenutzerId, Stufenregel.Wort(eintrag.Stufe));
        }

        string? vorher = null;
        if (gesetzt.Vorher is Boardstufe bisher)
        {
            vorher = Stufenregel.Wort(bisher);
        }

        return Results.Ok(new Rechtantwort(eintrag.Kuerzel, eintrag.Name, Stufenregel.Wort(eintrag.Stufe), eintrag.Seit, vorher));
    }

    private static IResult Entzogen(Entzugsergebnis.Entzogen entzogen)
    {
        Log.Information("recht.entzogen boardId={BoardId} benutzerId={BenutzerId} boardstufe={Boardstufe}",
            entzogen.BoardId, entzogen.BenutzerId, Stufenregel.Wort(entzogen.Stufe));
        return Results.NoContent();
    }

    private static IResult WeiseKoerperAb(HttpContext kontext, Rechtergebnis.KoerperUngueltig ungueltig) => ungueltig.Code switch
    {
        "anfrage.kein-json" => WeiseAb(kontext, 415, ungueltig.Code, "kein-json", ungueltig.BoardId),
        "anfrage.zu-gross" => WeiseAb(kontext, 413, ungueltig.Code, "zu-gross", ungueltig.BoardId),
        "anfrage.zu-langsam" => WeiseAb(kontext, 408, ungueltig.Code, "zu-langsam", ungueltig.BoardId),
        _ => WeiseAb(kontext, 400, ungueltig.Code, "ungueltig", ungueltig.BoardId)
    };

    // Das Board bleibt namenlos: unsichtbar und unbekannt antworten gleich, ohne Id in der Zeile.
    private static IResult BoardUnbekannt(HttpContext kontext)
    {
        Log.Information("recht.abgewiesen grund={Grund}", "board-unbekannt");
        return Results.Json(Abweisung.Merke(kontext, BoardNichtGefunden), statusCode: 404);
    }

    // Nie Slug, Kürzel oder Körper im Wortlaut: die Board-Id steht nur, wenn der Aufrufer das Board sieht.
    private static IResult WeiseAb(HttpContext kontext, int status, string code, string grund, int boardId)
    {
        Log.Information("recht.abgewiesen grund={Grund} boardId={BoardId}", grund, boardId);
        if ((status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1")
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, code), statusCode: status);
    }

    private sealed record Stufenangabe([property: JsonRequired] string Stufe);
}
