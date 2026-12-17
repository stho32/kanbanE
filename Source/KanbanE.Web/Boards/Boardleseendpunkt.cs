using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Nutzung;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Signale;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Microsoft.AspNetCore.Http.Features;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class Boardleseendpunkt
{
    private const string Pfad = "/api/boards";
    private const string GrundNichtGefunden = "board.nicht-gefunden";
    private const string Kartenmetadaten = " Karten nennen klasse, labels, faellig und herkunft.";

    public static void Bilde(IEndpointRouteBuilder app, SichtbareBoardsLesen sammlung, BoardAnsehen ansehen, KartenSeiteLesen seiten,
        BoardAlsBenutztMerken merken, KlassenAuskunft klassen, SignalAuskunft signale, Anwendungsbindungen bindungen)
    {
        Func<HttpContext, Task<IResult>> liesSammlung = kontext => LiesSammlungAsync(kontext, sammlung);
        Func<HttpContext, string, Task<IResult>> liesBoard = (kontext, slug) => LiesBoardAsync(kontext, slug, ansehen, klassen, signale, bindungen);
        Func<HttpContext, string, string, Task<IResult>> liesSeite = (kontext, slug, id) => LiesSeiteAsync(kontext, slug, id, seiten);
        Func<HttpContext, string, Task<IResult>> merke = (kontext, slug) => MerkeAsync(kontext, slug, merken);
        app.MapGet(Pfad, liesSammlung).Wirkung(Wirkungen.Sichtbare).AuchMitKey().Beschreibe("Liest eine Seite der sichtbaren Boards, optional passend zur Suche.")
            .Abfrage("sortierung", "Erlaubt ist „zuletzt“. Nicht zusammen mit einem nicht leeren Suchtext verwenden.")
            .Abfrage("q", "Suchtext mit bis zu 100 UTF-16-Einheiten nach dem Entfernen von Leerraum am Rand, ohne Steuerzeichen.")
            .Abfragezahl("seite", "Seitennummer ab 1 (Vorgabe 1).")
            .Abfragezahl("proSeite", "1 bis 100 Boards je Seite (Vorgabe 40).")
            .Produces<Boardauswahlantwort>()
            .Fehler(400, "lesen.sortierung-ungueltig | lesen.seite-ungueltig | lesen.pro-seite-ungueltig | lesen.suche-ungueltig | lesen.sortierung-mit-suche");
        app.MapGet(Pfad + "/{slug}", liesBoard).Wirkung(Wirkungen.BoardLesen).AuchMitKey().Beschreibe("Liest das sichtbare Board mit Spalten und erster Kartenseite je Spalte." + Kartenmetadaten)
            .Abfragezahl("kartenProSpalte", "0 bis 200 Karten je Spalte (Vorgabe 50).")
            .Produces<Boardsichtantwort>().Fehler(400, "lesen.karten-pro-spalte-ungueltig").Fehler(404, GrundNichtGefunden);
        app.MapGet(Pfad + "/{slug}/spalten/{id}/karten", liesSeite).Wirkung(Wirkungen.BoardLesen).AuchMitKey().Beschreibe("Liest eine Kartenseite innerhalb der angegebenen Spalte." + Kartenmetadaten)
            .Abfrage("nach", "Optionaler Cursor aus „weiter“ einer vorigen Seite derselben Spalte.")
            .Abfragezahl("limit", "Kartenzahl je Seite: 1 <= limit <= 200 (Vorgabe 50).")
            .Produces<Kartenseitenantwort>().Fehler(400, "spalte.ungueltig | lesen.limit-ungueltig | lesen.cursor-ungueltig").Fehler(404, GrundNichtGefunden);
        app.MapPost(Pfad + "/{slug}/benutzt", merke).Wirkung(Wirkungen.Eigen).Beschreibe("Merkt das sichtbare Board als benutzt. Der Aufruf hat keinen Körper.")
            .Produces(204).Fehler(404, GrundNichtGefunden).Fehler(413, "anfrage.zu-gross");
    }

    private static async Task<IResult> LiesSammlungAsync(HttpContext kontext, SichtbareBoardsLesen sammlung)
    {
        var abfrage = kontext.Request.Query;
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await sammlung.AusfuehrenAsync(benutzer, Abfragewert.Aus(abfrage["sortierung"]), Abfragewert.Aus(abfrage["seite"]),
            Abfragewert.Aus(abfrage["proSeite"]), Abfragewert.Aus(abfrage["q"]), kontext.RequestAborted);
        return ergebnis switch
        {
            Boardauswahlergebnis.Gefunden gefunden => AntworteMitAuswahl(gefunden, benutzer),
            Boardauswahlergebnis.FalscheLeseform ungueltig => FalscheLeseform(kontext, ungueltig.Grund),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens der Board-Liste ist unbekannt.")
        };
    }

    private static IResult AntworteMitAuswahl(Boardauswahlergebnis.Gefunden gefunden, AngemeldeterBenutzer benutzer)
    {
        var suchlaenge = (gefunden.Form as Suchform)?.Suchlaenge;
        Log.Information("boards.gelesen benutzerId={BenutzerId} seite={Seite} proSeite={ProSeite} zeilen={Zeilen} suche_laenge={suche_laenge}",
            benutzer.Id, gefunden.Form.Seite, gefunden.Form.ProSeite, gefunden.GelieferteZeilen, suchlaenge.GetValueOrDefault());
        var boards = new List<Boardauswahlantwort.Eintrag>(gefunden.Auswahl.Boardanzahl);
        foreach (var eintrag in gefunden.Auswahl)
        {
            boards.Add(new Boardauswahlantwort.Eintrag(eintrag.Slug, eintrag.Titel));
        }

        return Results.Ok(new Boardauswahlantwort(boards.AsReadOnly(), gefunden.Auswahl.HatWeitere, gefunden.Archivierte));
    }

    private static async Task<IResult> LiesBoardAsync(HttpContext kontext, string slug, BoardAnsehen ansehen,
        KlassenAuskunft klassen, SignalAuskunft signale, Anwendungsbindungen bindungen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var kartenProSpalte = Abfragewert.Aus(kontext.Request.Query["kartenProSpalte"]);
        var ergebnis = await ansehen.AusfuehrenAsync(benutzer, slug, kartenProSpalte, kontext.RequestAborted);
        return ergebnis switch
        {
            Boardleseergebnis.Gefunden gefunden => await AntworteMitBoardAsync(gefunden, benutzer, klassen, signale, bindungen, kontext.RequestAborted),
            Boardleseergebnis.NichtGefunden => AntworteNichtGefunden(kontext, "lesen"),
            Boardleseergebnis.FalscheLeseform ungueltig => FalscheLeseform(kontext, ungueltig.Grund),
            _ => throw new InvalidOperationException("Der Ausgang des Board-Lesens ist unbekannt.")
        };
    }

    private static async Task<IResult> AntworteMitBoardAsync(Boardleseergebnis.Gefunden gefunden, AngemeldeterBenutzer benutzer,
        KlassenAuskunft klassen, SignalAuskunft signale, Anwendungsbindungen bindungen, CancellationToken ct)
    {
        var wirksameKlassen = await klassen.WirksamFuerBoardAsync(gefunden.Sicht.Id, ct);
        var eingerichteteSignale = await signale.LiesAsync(ct);
        var anwendungen = await bindungen.LiesAsync(gefunden.Sicht.Id, ct);
        Log.Information("board.gelesen benutzerId={BenutzerId} boardId={BoardId} kartenProSpalte={KartenProSpalte} zeilen={Zeilen}",
            benutzer.Id, gefunden.Sicht.Id, gefunden.Form.KartenProSpalte, gefunden.GelieferteZeilen);
        return Results.Ok(Boardsichtantwort.Aus(gefunden.Sicht, wirksameKlassen, eingerichteteSignale, anwendungen));
    }

    private static async Task<IResult> LiesSeiteAsync(HttpContext kontext, string slug, string spalte, KartenSeiteLesen seiten)
    {
        var abfrage = kontext.Request.Query;
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await seiten.AusfuehrenAsync(benutzer, slug, spalte, Abfragewert.Aus(abfrage["nach"]), Abfragewert.Aus(abfrage["limit"]),
            kontext.RequestAborted);
        return ergebnis switch
        {
            Kartenseitenergebnis.Gefunden gefunden => AntworteMitSeite(gefunden, benutzer),
            Kartenseitenergebnis.NichtGefunden => AntworteNichtGefunden(kontext, "seite"),
            Kartenseitenergebnis.FalscheLeseform ungueltig => FalscheLeseform(kontext, ungueltig.Grund),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens einer Kartenseite ist unbekannt.")
        };
    }

    private static IResult AntworteMitSeite(Kartenseitenergebnis.Gefunden gefunden, AngemeldeterBenutzer benutzer)
    {
        var mitCursor = gefunden.Form.Nach is not null;
        Log.Information("karten.gelesen benutzerId={BenutzerId} boardId={BoardId} spalteId={SpalteId} limit={Limit} mitCursor={MitCursor} zeilen={Zeilen}",
            benutzer.Id, gefunden.BoardId, gefunden.SpalteId, gefunden.Form.Limit, mitCursor, gefunden.GelieferteZeilen);
        return Results.Ok(Kartenseitenantwort.Aus(gefunden.Seite));
    }

    private static async Task<IResult> MerkeAsync(HttpContext kontext, string slug, BoardAlsBenutztMerken merken)
    {
        var grenze = kontext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (grenze is { IsReadOnly: false })
        {
            grenze.MaxRequestBodySize = 0;
        }

        var hatKoerper = kontext.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true;
        if (hatKoerper)
        {
            Log.Warning("board.abgewiesen grund={Grund}", "koerper-beim-merken");
            await LehneKoerperAbAsync(kontext);
            return Results.Empty;
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await merken.AusfuehrenAsync(benutzer, slug, kontext.RequestAborted);
        return ergebnis switch
        {
            Merkergebnis.Gemerkt gemerkt => AntworteGemerkt(gemerkt, benutzer),
            Merkergebnis.BoardNichtSichtbar => AntworteNichtGefunden(kontext, "merken"),
            _ => throw new InvalidOperationException("Der Ausgang des Merkens ist unbekannt.")
        };
    }

    private static IResult AntworteGemerkt(Merkergebnis.Gemerkt gemerkt, AngemeldeterBenutzer benutzer)
    {
        Log.Debug("board.gemerkt benutzerId={BenutzerId} boardId={BoardId}", benutzer.Id, gemerkt.BoardId);
        return Results.NoContent();
    }

    private static async Task LehneKoerperAbAsync(HttpContext kontext)
    {
        kontext.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        kontext.Response.Headers.Connection = "close";
        await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, "anfrage.zu-gross"), kontext.RequestAborted);
        var istGestueckelt = kontext.Request.ContentLength is null;
        if (istGestueckelt)
        {
            // Ohne angekündigte Länge endet die Verbindung, bevor der Transport den Körper weiter einliest.
            await kontext.Response.CompleteAsync();
            kontext.Abort();
        }
    }

    internal static IResult AntworteNichtGefunden(HttpContext kontext, string weg)
    {
        Log.Information("board.nicht-gefunden weg={Weg}", weg);
        return Results.Json(Abweisung.Merke(kontext, GrundNichtGefunden), statusCode: StatusCodes.Status404NotFound);
    }

    internal static IResult FalscheLeseform(HttpContext kontext, Leseformgrund grund)
    {
        var fehler = grund switch
        {
            Leseformgrund.Spalte => "spalte.ungueltig",
            Leseformgrund.KartenProSpalte => "lesen.karten-pro-spalte-ungueltig",
            Leseformgrund.Limit => "lesen.limit-ungueltig",
            Leseformgrund.Cursor => "lesen.cursor-ungueltig",
            Leseformgrund.Zustand => "lesen.zustand-ungueltig",
            Leseformgrund.Sortierung => "lesen.sortierung-ungueltig",
            Leseformgrund.Seite => "lesen.seite-ungueltig",
            Leseformgrund.ProSeite => "lesen.pro-seite-ungueltig",
            Leseformgrund.Suche => "lesen.suche-ungueltig",
            Leseformgrund.SortierungMitSuche => "lesen.sortierung-mit-suche",
            _ => throw new ArgumentOutOfRangeException(nameof(grund), grund, "Unbekannter Grund einer ungültigen Leseform.")
        };
        Log.Information("board.lesen-abgewiesen grund={Grund}", fehler);
        return Results.BadRequest(Abweisung.Merke(kontext, fehler));
    }
}
