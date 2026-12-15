using System.Text.Json;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Termine;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter der Handlungen an den Terminen eines Boards (A00137, ADR-0084): Schreiben nur Administrator des Boards und Superadmin, mit Sitzung oder Key als eigene Person (ADR-0101, I0046); ein Agent bekommt
// 403 agent.einstellung-gesperrt vom Host, vor Pfad, Körper und Board; Lesen für jeden, der das aktive Board sieht, auch mit Key. Reihenfolge der Abweisung: 401 → 403 Agent → 400 Id → 404 Board
// → 403 Recht → 415 → 400 Körper → 400 Werte → 404 Termin → 409. Der Körper hat höchstens 2 KiB und wird vor dem Puffern geprüft; Namen stehen nie im Protokoll und nie in einer Meldung.
internal static class Termineendpunkt
{
    private const int HoechstgroesseInByte = 2048;
    private const string Sammlung = "/api/boards/{slug}/termine";
    private const string Einzeln = Sammlung + "/{id}";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string BoardUnbekannt = "board.nicht-gefunden";
    private const string UngueltigeForm = "anfrage.ungueltig";
    private const string IdUngueltig = "termin.id-ungueltig";
    private const string VersionUngueltig = "termin.version-ungueltig";
    private const string TerminUnbekannt = "termin.nicht-gefunden";
    private const string Verboten = KeinRecht;
    private const string Werte = UngueltigeForm + " | termin.name-leer | termin.name-ungueltig | termin.name-zu-lang | termin.datum-ungueltig | termin.farbe-ungueltig | termin.linie-ungueltig | termin.staerke-ungueltig";
    private static readonly string[] Felder = ["name", "datum", "farbe", "linie", "staerke"];

    public static void Bilde(IEndpointRouteBuilder app, Terminzugang zugang, Boardtermine lesen, TerminAnlegen anlegen, TerminAendern aendern, TerminEntfernen entfernen)
    {
        app.MapGet(Sammlung, (HttpContext kontext, string slug) => LiesAsync(kontext, slug, lesen)).Wirkung(Wirkungen.BoardLesen).AuchMitKey()
            .Beschreibe("Liest die Termine eines sichtbaren Boards nach Datum, Name, Id (auch mit Key).")
            .Produces<Terminantwort>().Fehler(401, "anmeldung.erforderlich").Fehler(404, BoardUnbekannt);
        app.MapPost(Sammlung, (HttpContext kontext, string slug) => LegeAnAsync(kontext, slug, zugang, anlegen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Setzt einen Termin (Name, Datum, Farbe, Linie, Stärke), höchstens 20 je Board; Administrator (auch mit Key).")
            .BeschreibeKoerper<Termineingabekoerper>().Produces<Termin>(201)
            .Fehler(400, Werte).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt)
            .Fehler(409, "termin.name-vergeben | termin.zu-viele").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapPut(Einzeln, (HttpContext kontext, string slug, string id) => AendereAsync(kontext, slug, id, zugang, aendern)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Ändert einen Termin mit dem gesehenen Stand (version); Administrator (auch mit Key).")
            .BeschreibeKoerper<Terminaenderungskoerper>().Produces<Termin>()
            .Fehler(400, Werte + " | " + IdUngueltig + " | termin.version-ungueltig").Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten)
            .Fehler(404, BoardUnbekannt + " | " + TerminUnbekannt).Fehler(409, "termin.veraltet | termin.name-vergeben").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapDelete(Einzeln, (HttpContext kontext, string slug, string id) => EntferneAsync(kontext, slug, id, zugang, entfernen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Entfernt einen Termin ohne Körper, nur solange sein Stand der gesehene ist (?version=n); Administrator (auch mit Key).")
            .Abfragezahl("version", "Stand des Termins, wie gelesen (ganze Zahl ab 1); Pflicht — ein veralteter Stand entfernt nichts (409).")
            .Produces(204).Fehler(400, IdUngueltig + " | " + UngueltigeForm + " | " + VersionUngueltig).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten)
            .Fehler(404, BoardUnbekannt + " | " + TerminUnbekannt).Fehler(409, "termin.veraltet");
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string slug, Boardtermine lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var liste = await lesen.LiesFuerAsync(benutzer, slug, kontext.RequestAborted);
        if (liste is null)
        {
            return WeiseAb(kontext, 404, BoardUnbekannt);
        }

        kontext.Response.Headers.CacheControl = "no-store";
        return Results.Json(new Terminantwort([.. liste]));
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, string slug, Terminzugang zugang, TerminAnlegen anlegen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Terminzugang.DarfEinrichten(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId, mitVersion: false);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        var werte = koerper.Werte!;
        var ergebnis = await anlegen.AusfuehrenAsync(benutzer, erlaubt, werte.Name, werte.Datum, werte.Farbe, werte.Linie, werte.Staerke, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, string slug, string id, Terminzugang zugang, TerminAendern aendern)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Terminzugang.DarfEinrichten(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        if (Terminnummer.Lies(id) is not int terminId)
        {
            return WeiseAb(kontext, 400, IdUngueltig);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId, mitVersion: true);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        var werte = koerper.Werte!;
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, erlaubt, terminId, werte.Name, werte.Datum, werte.Farbe, werte.Linie, werte.Staerke, werte.Version, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> EntferneAsync(HttpContext kontext, string slug, string id, Terminzugang zugang, TerminEntfernen entfernen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Terminzugang.DarfEinrichten(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        if (Terminnummer.Lies(id) is not int terminId)
        {
            return WeiseAb(kontext, 400, IdUngueltig);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var hatKoerper = await HatKoerperAsync(kontext);
        if (hatKoerper)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var stand = Terminstand.Lies(kontext.Request.Query);
        if (stand.IstUngueltig)
        {
            return WeiseAb(kontext, 400, VersionUngueltig, erlaubt.BoardId);
        }

        var ergebnis = await entfernen.AusfuehrenAsync(benutzer, erlaubt, terminId, stand.Version, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    // Der Weg liest keinen Körper: höchstens ein Byte wird gelesen, jedes Byte ist ein Fehler (ein leerer Körper mit Standardkopf ist keiner).
    private static async Task<bool> HatKoerperAsync(HttpContext kontext)
    {
        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, 0);
        return inhalt is null || inhalt.Length > 0;
    }

    private static async Task<Koerper> LiesKoerperAsync(HttpContext kontext, int boardId, bool mitVersion)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Koerper.Mit(WeiseAb(kontext, 415, "anfrage.kein-json", boardId));
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);
        if (inhalt is null)
        {
            return Koerper.Mit(WeiseAb(kontext, 400, UngueltigeForm, boardId));
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        var werte = dokument is null ? null : Terminkoerper.Lies(dokument, mitVersion);
        if (werte is null)
        {
            return Koerper.Mit(WeiseAb(kontext, 400, UngueltigeForm, boardId));
        }

        return Koerper.Von(werte);
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Terminergebnis ergebnis)
    {
        switch (ergebnis)
        {
            case Terminergebnis.Angelegt angelegt:
                Log.Information("board.termin angelegt boardId={BoardId} terminId={TerminId} benutzerId={BenutzerId}", angelegt.BoardId, angelegt.Termin.Id, benutzerId);
                return Results.Json(angelegt.Termin, statusCode: StatusCodes.Status201Created);
            case Terminergebnis.Geaendert geaendert:
                Log.Information("board.termin geaendert boardId={BoardId} terminId={TerminId} benutzerId={BenutzerId}", geaendert.BoardId, geaendert.Termin.Id, benutzerId);
                return Results.Ok(geaendert.Termin);
            case Terminergebnis.Unveraendert unveraendert:
                return Results.Ok(unveraendert.Termin);
            case Terminergebnis.Entfernt entfernt:
                Log.Information("board.termin entfernt boardId={BoardId} terminId={TerminId} benutzerId={BenutzerId}", entfernt.BoardId, entfernt.TerminId, benutzerId);
                return Results.NoContent();
            default:
                return WeiseAbNachErgebnis(kontext, ergebnis);
        }
    }

    private static IResult WeiseAbNachErgebnis(HttpContext kontext, Terminergebnis ergebnis) => ergebnis switch
    {
        Terminergebnis.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Terminergebnis.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Terminergebnis.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        Terminergebnis.AngabeFehlt fehlt => WeiseAb(kontext, 400, UngueltigeForm, fehlt.BoardId),
        Terminergebnis.WertAbgewiesen abgewiesen => WeiseAb(kontext, 400, abgewiesen.Fehlercode, abgewiesen.BoardId),
        Terminergebnis.TerminUnbekannt unbekannt => WeiseAb(kontext, 404, TerminUnbekannt, unbekannt.BoardId),
        Terminergebnis.Veraltet veraltet => WeiseAb(kontext, 409, "termin.veraltet", veraltet.BoardId),
        Terminergebnis.NameVergeben vergeben => WeiseAb(kontext, 409, "termin.name-vergeben", vergeben.BoardId),
        Terminergebnis.ZuViele zuViele => WeiseAb(kontext, 409, "termin.zu-viele", zuViele.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Termine-Handlung ist unbekannt.")
    };

    private static IResult WeiseAbNachZugriff(HttpContext kontext, Einstellungszugriff zugriff) => zugriff switch
    {
        Einstellungszugriff.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Einstellungszugriff.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Einstellungszugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung der Termine-Handlung ist unbekannt.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        var antwort = Abweisung.Merke(kontext, grund);
        Protokolliere(grund, boardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(antwort, statusCode: status);
    }

    // Der Grund steht im Protokoll, nie ein Name oder ein Datum.
    private static void Protokolliere(string grund, int? boardId)
    {
        if (boardId is int id)
        {
            Log.Information("board.termine-abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.termine-abgewiesen grund={Grund}", grund);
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

    // Die fünf Werte (und beim Ändern der Stand) aus dem Körper: genau die bekannten Felder, jedes genau einmal, Zeichenketten als Zeichenketten, der Stand als ganze Zahl.
    internal static class Terminkoerper
    {
        public static Terminwerte? Lies(JsonDocument dokument, bool mitVersion)
        {
            var erlaubte = mitVersion ? [.. Felder, "version"] : Felder;
            var gesehen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var eigenschaft in dokument.RootElement.EnumerateObject())
            {
                var istBekanntUndNeu = erlaubte.Contains(eigenschaft.Name, StringComparer.Ordinal) && gesehen.Add(eigenschaft.Name);
                if (!istBekanntUndNeu)
                {
                    return null;
                }
            }

            var hatAlle = gesehen.Count == erlaubte.Length;
            var sindTexte = hatAlle && Felder.All(name => dokument.RootElement.GetProperty(name).ValueKind == JsonValueKind.String);
            if (!sindTexte)
            {
                return null;
            }

            long? version = null;
            if (mitVersion && !LiesVersion(dokument.RootElement.GetProperty("version"), out version))
            {
                return null;
            }

            return new Terminwerte(Text(dokument, "name"), Text(dokument, "datum"), Text(dokument, "farbe"), Text(dokument, "linie"), Text(dokument, "staerke"), version);
        }

        private static string Text(JsonDocument dokument, string name) => dokument.RootElement.GetProperty(name).GetString()!;

        // Eine ganze Zahl ohne Bruch und Exponenten; eine zu große gilt als ungültiger Stand (400 termin.version-ungueltig), kein Typfehler.
        private static bool LiesVersion(JsonElement feld, out long? version)
        {
            version = null;
            if (feld.ValueKind != JsonValueKind.Number)
            {
                return false;
            }

            if (feld.TryGetInt64(out var zahl))
            {
                version = zahl;
                return true;
            }

            var roh = feld.GetRawText();
            var istGanzzahl = roh.Length > 0 && roh.TrimStart('-').All(char.IsAsciiDigit) && roh.TrimStart('-').Length > 0;
            if (!istGanzzahl)
            {
                return false;
            }

            version = roh.StartsWith('-') ? long.MinValue : long.MaxValue;
            return true;
        }
    }

    internal sealed record Terminwerte(string Name, string Datum, string Farbe, string Linie, string Staerke, long? Version);

    private readonly record struct Koerper(Terminwerte? Werte, IResult? Abweisung)
    {
        public static Koerper Mit(IResult abweisung) => new(null, abweisung);

        public static Koerper Von(Terminwerte werte) => new(werte, null);
    }

    internal sealed record Termineingabekoerper([property: System.Text.Json.Serialization.JsonRequired] string Name, [property: System.Text.Json.Serialization.JsonRequired] string Datum,
        [property: System.Text.Json.Serialization.JsonRequired] string Farbe, [property: System.Text.Json.Serialization.JsonRequired] string Linie, [property: System.Text.Json.Serialization.JsonRequired] string Staerke);

    internal sealed record Terminaenderungskoerper([property: System.Text.Json.Serialization.JsonRequired] string Name, [property: System.Text.Json.Serialization.JsonRequired] string Datum,
        [property: System.Text.Json.Serialization.JsonRequired] string Farbe, [property: System.Text.Json.Serialization.JsonRequired] string Linie, [property: System.Text.Json.Serialization.JsonRequired] string Staerke,
        [property: System.Text.Json.Serialization.JsonRequired] int Version);

    internal sealed record Terminantwort(Termin[] Termine);
}
