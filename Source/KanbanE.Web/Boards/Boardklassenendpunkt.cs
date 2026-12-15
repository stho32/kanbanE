using System.Text.Json;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Boardklassen;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter der Handlungen an den Klassen eines Boards (A00133, ADR-0082): nur Administrator des Boards und Superadmin, mit Sitzung oder Key als eigene Person (ADR-0101, I0046) — ein Agent bekommt
// 403 agent.einstellung-gesperrt vom Host, vor Pfad, Körper und Board. Reihenfolge der Abweisung wie bei den Spalten: 401 → 403 Sitzung → 403 Agent → 400 Pfad → 404 Board → 403 Recht → 415 → 413 → 400 → 404 Klasse → 409.
// Körper höchstens 2 KiB, vor dem Puffern geprüft; Bezeichnungen stehen nie im Protokoll und nie in einer Meldung.
internal static class Boardklassenendpunkt
{
    private const int HoechstgroesseInByte = 2048;
    private const string Quellenpfad = "/api/boards/{slug}/klassenquelle";
    private const string Sammlung = "/api/boards/{slug}/klassen";
    private const string Einzeln = Sammlung + "/{schluessel}";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string BoardUnbekannt = "board.nicht-gefunden";
    private const string UngueltigeForm = "anfrage.ungueltig";
    private const string Verboten = KeinRecht;
    private const string Schluesselfehler = "klasse.schluessel-ungueltig | klasse.schluessel-reserviert";
    private const string Werte = UngueltigeForm + " | " + Schluesselfehler + " | klasse.bezeichnung-ungueltig | klasse.farbe-ungueltig | klasse.farbe-kontrast";
    private const string KlasseUnbekannt = "klasse.unbekannt";
    private const string VorgabeGilt = "klasse.vorgabe-gilt";
    private const string ListeGeaendert = "klasse.liste-geaendert";
    private const string KlasseGeaendert = "klasse.geaendert";

    public static void Bilde(IEndpointRouteBuilder app, Boardklassenzugang zugang, KlassenquelleSetzen quelle, BoardklasseAnlegen anlegen, BoardklasseAendern aendern,
        BoardklasseEntfernen entfernen)
    {
        app.MapPost(Sammlung, (HttpContext kontext, string slug) => LegeAnAsync(kontext, slug, zugang, anlegen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Legt eine eigene Klasse am Ende der Liste des Boards an, als Administrator (auch mit Key). Unter „keine“ beginnt dabei die eigene Liste; unter „vorgabe“ gilt die Vorgabe.")
            .BeschreibeKoerper<Anlageeingabe>().Produces<Klasse>(201)
            .Fehler(400, Werte).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt)
            .Fehler(409, "klasse.schluessel-vergeben | klasse.bezeichnung-vergeben | klasse.zu-viele | klasse.schluessel-erschoepft | " + VorgabeGilt)
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapPut(Einzeln, (HttpContext kontext, string slug, string schluessel) => AendereAsync(kontext, slug, schluessel, zugang, aendern)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Ändert Bezeichnung und Farbe einer eigenen Klasse des Boards, als Administrator (auch mit Key). Der Schlüssel bleibt fest.")
            .BeschreibeKoerper<Aenderungseingabe>().Produces<Klasse>()
            .Fehler(400, Werte).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt + " | " + KlasseUnbekannt)
            .Fehler(409, "klasse.bezeichnung-vergeben | " + VorgabeGilt + " | " + KlasseGeaendert).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapDelete(Einzeln, (HttpContext kontext, string slug, string schluessel) => EntferneAsync(kontext, slug, schluessel, zugang, entfernen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Entfernt eine eigene Klasse aus der Liste des Boards, als Administrator (auch mit Key). Karten behalten ihren Schlüssel. Der Weg liest keinen Körper.")
            .Abfrage("bezeichnung", "Bezeichnung, wie gesehen.")
            .Abfrage("farbe", "Farbe, wie gesehen.")
            .Produces(204).Fehler(400, Schluesselfehler + " | " + UngueltigeForm).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt + " | " + KlasseUnbekannt)
            .Fehler(409, VorgabeGilt + " | " + KlasseGeaendert);
        app.MapPut(Quellenpfad, (HttpContext kontext, string slug) => SetzeQuelleAsync(kontext, slug, zugang, quelle)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Wählt die Quelle der Klassen eines Boards (vorgabe, eigene, keine) als Administrator (auch mit Key); die Antwort nennt Quelle und wirksame Klassen.")
            .BeschreibeKoerper<Quelleneingabe>().Produces<Quellenantwort>()
            .Fehler(400, UngueltigeForm + " | klasse.quelle-ungueltig").Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten)
            .Fehler(404, BoardUnbekannt).Fehler(409, ListeGeaendert).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> SetzeQuelleAsync(HttpContext kontext, string slug, Boardklassenzugang zugang, KlassenquelleSetzen quelle)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        using var dokument = koerper.Dokument!;
        var wort = Jsonanfrage.Textfeld(dokument, "quelle");
        if (wort is null)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var gesehen = LiesGeseheneSchluessel(dokument);
        if (gesehen.IstUngueltig)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var ergebnis = await quelle.AusfuehrenAsync(benutzer, erlaubt, wort, gesehen.Schluessel, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, string slug, Boardklassenzugang zugang, BoardklasseAnlegen anlegen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        using var dokument = koerper.Dokument!;
        var ergebnis = await anlegen.AusfuehrenAsync(benutzer, erlaubt, Jsonanfrage.Textfeld(dokument, "schluessel"), Jsonanfrage.Textfeld(dokument, "bezeichnung"),
            Jsonanfrage.Textfeld(dokument, "farbe"), kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, string slug, string schluessel, Boardklassenzugang zugang, BoardklasseAendern aendern)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Boardklassenzugang.DarfEinrichten(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        var pfadfehler = Klassenpfad.Pruefe(schluessel);
        if (pfadfehler is not null)
        {
            return WeiseAb(kontext, 400, pfadfehler);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        using var dokument = koerper.Dokument!;
        var gesehen = LiesGeseheneWerte(dokument);
        if (gesehen.IstUngueltig)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var ergebnis = await aendern.AusfuehrenAsync(benutzer, erlaubt, schluessel, Jsonanfrage.Textfeld(dokument, "bezeichnung"), Jsonanfrage.Textfeld(dokument, "farbe"), gesehen.Erwartung,
            kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> EntferneAsync(HttpContext kontext, string slug, string schluessel, Boardklassenzugang zugang, BoardklasseEntfernen entfernen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Boardklassenzugang.DarfEinrichten(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        var pfadfehler = Klassenpfad.Pruefe(schluessel);
        if (pfadfehler is not null)
        {
            return WeiseAb(kontext, 400, pfadfehler);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var erwartung = LiesErwartung(kontext);
        if (erwartung is null)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var ergebnis = await entfernen.AusfuehrenAsync(benutzer, erlaubt, schluessel, erwartung, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    // „erwartet“ des Quellenwechsels: fehlt das Feld, bindet sich der Aufruf nicht; sonst ein Feld aus Zeichenketten (die Schlüssel, die der Mensch gesehen hat).
    private static (bool IstUngueltig, IReadOnlyCollection<string>? Schluessel) LiesGeseheneSchluessel(JsonDocument dokument)
    {
        if (!dokument.RootElement.TryGetProperty("erwartet", out var feld))
        {
            return (false, null);
        }

        var istListe = feld.ValueKind == JsonValueKind.Array;
        if (!istListe || feld.EnumerateArray().Any(eintrag => eintrag.ValueKind != JsonValueKind.String))
        {
            return (true, null);
        }

        return (false, [.. feld.EnumerateArray().Select(eintrag => eintrag.GetString()!)]);
    }

    // „erwartet“ des Änderns: fehlt das Feld, bindet sich der Aufruf nicht; sonst ein Objekt, dessen Felder bezeichnung und farbe (je höchstens einmal, nur Zeichenketten) nennen, was der
    // Aufrufer vor sich hatte.
    private static (bool IstUngueltig, Klassenerwartung? Erwartung) LiesGeseheneWerte(JsonDocument dokument)
    {
        if (!dokument.RootElement.TryGetProperty("erwartet", out var feld))
        {
            return (false, null);
        }

        var hatNurTexte = feld.ValueKind == JsonValueKind.Object && feld.EnumerateObject().All(eintrag => eintrag.Value.ValueKind == JsonValueKind.String &&
            eintrag.Name is "bezeichnung" or "farbe");
        if (!hatNurTexte)
        {
            return (true, null);
        }

        return (false, new Klassenerwartung(TextOderNull(feld, "bezeichnung"), TextOderNull(feld, "farbe")));
    }

    private static string? TextOderNull(JsonElement objekt, string name) => objekt.TryGetProperty(name, out var wert) ? wert.GetString() : null;

    // Die Erwartung des Entfernens aus der Adresse (kein Körper): jeder Parameter höchstens einmal; null = die Adresse ist unbrauchbar.
    private static Klassenerwartung? LiesErwartung(HttpContext kontext)
    {
        var bezeichnung = Abfragewert.Aus(kontext.Request.Query["bezeichnung"]);
        var farbe = Abfragewert.Aus(kontext.Request.Query["farbe"]);
        if (bezeichnung.KommtMehrfach || farbe.KommtMehrfach)
        {
            return null;
        }

        return new Klassenerwartung(bezeichnung.Text, farbe.Text);
    }

    // Typ, Größe und Form des Körpers in dieser Reihenfolge, erst nach dem Recht.
    private static async Task<Koerper> LiesKoerperAsync(HttpContext kontext, int boardId)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Koerper.Mit(WeiseAb(kontext, 415, "anfrage.kein-json", boardId));
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);
        if (inhalt is null)
        {
            return Koerper.Mit(WeiseAb(kontext, 413, "anfrage.zu-gross", boardId));
        }

        var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return Koerper.Mit(WeiseAb(kontext, 400, UngueltigeForm, boardId));
        }

        return Koerper.Von(dokument);
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Boardklassenergebnis ergebnis)
    {
        switch (ergebnis)
        {
            case Boardklassenergebnis.QuelleGesetzt gesetzt:
                Log.Information("boardklasse.quelle-gesetzt boardId={BoardId} quelle={Quelle} benutzerId={BenutzerId}", gesetzt.BoardId, Klassenquellen.Wort(gesetzt.Quelle), benutzerId);
                return Results.Ok(new Quellenantwort(Klassenquellen.Wort(gesetzt.Quelle), [.. gesetzt.Klassen]));
            case Boardklassenergebnis.QuelleUnveraendert unveraendert:
                return Results.Ok(new Quellenantwort(Klassenquellen.Wort(unveraendert.Quelle), [.. unveraendert.Klassen]));
            case Boardklassenergebnis.Angelegt angelegt:
                Log.Information("boardklasse.angelegt boardId={BoardId} benutzerId={BenutzerId}", angelegt.BoardId, benutzerId);
                return Results.Json(angelegt.Klasse, statusCode: StatusCodes.Status201Created);
            case Boardklassenergebnis.Geaendert geaendert:
                Log.Information("boardklasse.geaendert boardId={BoardId} benutzerId={BenutzerId}", geaendert.BoardId, benutzerId);
                return Results.Ok(geaendert.Klasse);
            case Boardklassenergebnis.Unveraendert unveraendert:
                return Results.Ok(unveraendert.Klasse);
            case Boardklassenergebnis.Entfernt entfernt:
                Log.Information("boardklasse.entfernt boardId={BoardId} benutzerId={BenutzerId}", entfernt.BoardId, benutzerId);
                return Results.NoContent();
            default:
                return WeiseAbNachErgebnis(kontext, ergebnis);
        }
    }

    private static IResult WeiseAbNachErgebnis(HttpContext kontext, Boardklassenergebnis ergebnis) => ergebnis switch
    {
        Boardklassenergebnis.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Boardklassenergebnis.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Boardklassenergebnis.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        Boardklassenergebnis.QuelleAbgewiesen abgewiesen => WeiseAb(kontext, 400, "klasse.quelle-ungueltig", abgewiesen.BoardId),
        Boardklassenergebnis.AngabeFehlt fehlt => WeiseAb(kontext, 400, UngueltigeForm, fehlt.BoardId),
        Boardklassenergebnis.SchluesselAbgewiesen schluessel => WeiseAb(kontext, 400, schluessel.Fehlercode, schluessel.BoardId),
        Boardklassenergebnis.BezeichnungAbgewiesen bezeichnung => WeiseAb(kontext, 400, "klasse.bezeichnung-ungueltig", bezeichnung.BoardId),
        Boardklassenergebnis.FarbeAbgewiesen farbe => WeiseAb(kontext, 400, farbe.Fehlercode, farbe.BoardId),
        Boardklassenergebnis.KlasseUnbekannt unbekannt => WeiseAb(kontext, 404, KlasseUnbekannt, unbekannt.BoardId),
        Boardklassenergebnis.SchluesselVergeben vergeben => WeiseAb(kontext, 409, "klasse.schluessel-vergeben", vergeben.BoardId),
        Boardklassenergebnis.BezeichnungVergeben vergeben => WeiseAb(kontext, 409, "klasse.bezeichnung-vergeben", vergeben.BoardId),
        Boardklassenergebnis.ZuViele zuViele => WeiseAb(kontext, 409, "klasse.zu-viele", zuViele.BoardId),
        Boardklassenergebnis.Erschoepft erschoepft => WeiseAb(kontext, 409, "klasse.schluessel-erschoepft", erschoepft.BoardId),
        Boardklassenergebnis.VorgabeGilt gilt => WeiseAb(kontext, 409, VorgabeGilt, gilt.BoardId),
        Boardklassenergebnis.ListeGeaendert geaendert => WeiseAb(kontext, 409, ListeGeaendert, geaendert.BoardId),
        Boardklassenergebnis.KlasseGeaendert geaendert => WeiseAb(kontext, 409, KlasseGeaendert, geaendert.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Klassenhandlung ist unbekannt.")
    };

    private static IResult WeiseAbNachZugriff(HttpContext kontext, Einstellungszugriff zugriff) => zugriff switch
    {
        Einstellungszugriff.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Einstellungszugriff.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Einstellungszugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung der Klassenhandlung ist unbekannt.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        var antwort = Abweisung.Merke(kontext, grund);
        Protokolliere(grund, boardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(antwort, statusCode: status);
    }

    // Der Grund steht im Protokoll, nie eine Bezeichnung oder ein Schlüssel.
    private static void Protokolliere(string grund, int? boardId)
    {
        if (boardId is int id)
        {
            Log.Information("board.klassen-abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.klassen-abgewiesen grund={Grund}", grund);
        }
    }

    private static void SchliesseBeiEinsPunktEins(HttpContext kontext)
    {
        var istHttpEinsPunktEins = kontext.Request.Protocol == "HTTP/1.1";
        if (istHttpEinsPunktEins)
        {
            kontext.Response.Headers.Connection = "close";
        }
    }

    private readonly record struct Koerper(JsonDocument? Dokument, IResult? Abweisung)
    {
        public static Koerper Mit(IResult abweisung) => new(null, abweisung);

        public static Koerper Von(JsonDocument dokument) => new(dokument, null);
    }

    internal sealed record Anlageeingabe([property: System.Text.Json.Serialization.JsonRequired] string Schluessel, [property: System.Text.Json.Serialization.JsonRequired] string Bezeichnung,
        [property: System.Text.Json.Serialization.JsonRequired] string Farbe);

    internal sealed record Aenderungseingabe([property: System.Text.Json.Serialization.JsonRequired] string Bezeichnung, [property: System.Text.Json.Serialization.JsonRequired] string Farbe,
        Erwartung? Erwartet = null);

    internal sealed record Erwartung(string? Bezeichnung = null, string? Farbe = null);

    internal sealed record Quelleneingabe([property: System.Text.Json.Serialization.JsonRequired] string Quelle, string[]? Erwartet = null);

    internal sealed record Quellenantwort(string Quelle, Klasse[] Klassen);
}
