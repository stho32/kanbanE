using System.Text.Json;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Spalten;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter der fünf Handlungen an den Spalten (A00127, ADR-0078; Einstellungen: A00158, ADR-0103): nur Administrator des Boards und Superadmin, mit Sitzung oder Key als eigene Person (ADR-0101, I0046) — ein Agent (Key mit Kopf X-KanbanE-Wer) bekommt 403
// agent.einstellung-gesperrt vom Host, vor Pfad, Körper und Board. Reihenfolge der Abweisung: 401 → 403 Sitzung (Key an einem Sitzungsweg) → 403 Agent → 400 Pfad → 400 Pfad → 404 Board → 403 Recht → 415 → 413 → 400 → 404 Spalte → 409.
// Körper höchstens 2 KiB (Einstellungen: 4 KiB, eine Notiz aus 200 Codepunkten außerhalb der BMP allein sind 2400 Byte), vor dem Puffern geprüft; Namen und Notizen stehen nie im Protokoll und nie in einer Meldung.
internal static class Spaltenendpunkt
{
    private const int HoechstgroesseInByte = 2048;
    private const int HoechstgroesseDerEinstellungenInByte = 4096;
    private const string Sammlung = "/api/boards/{slug}/spalten";
    private const string Einzeln = Sammlung + "/{id}";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string BoardUnbekannt = "board.nicht-gefunden";
    private const string SpalteUnbekannt = "spalte.nicht-gefunden";
    private const string UngueltigeForm = "anfrage.ungueltig";
    private const string UngueltigeId = "spalte.ungueltig";
    private const string UngueltigerIndex = "spalte.index-ungueltig";
    private const string Namensfehler = "spalte.name-leer | spalte.name-zu-lang | spalte.name-ungueltig";
    private const string Einstellungsfehler = "spalte.wip-ungueltig | spalte.notiz-leer | spalte.notiz-zu-lang | spalte.notiz-ungueltig | spalte.farbe-ungueltig | spalte.eigentuemer-ungueltig | spalte.datumstrenner-ungueltig";
    private const string Verboten = KeinRecht;

    public static void Bilde(IEndpointRouteBuilder app, Spaltenzugang zugang, SpalteAnlegen anlegen, SpalteUmbenennen umbenennen, SpalteOrdnen ordnen,
        SpalteEntfernen entfernen, SpalteEinstellen einstellen)
    {
        app.MapPost(Sammlung, (HttpContext kontext, string slug) => LegeAnAsync(kontext, slug, zugang, anlegen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Legt eine Spalte an, am Ende oder an der genannten Stelle, als Administrator (auch mit Key).")
            .BeschreibeKoerper<Anlageeingabe>().Produces<Anlageantwort>(201)
            .Fehler(400, UngueltigeForm + " | " + Namensfehler + " | " + UngueltigerIndex).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten)
            .Fehler(404, BoardUnbekannt).Fehler(409, "spalte.name-vergeben | spalte.zu-viele").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapPut(Einzeln + "/name", (HttpContext kontext, string slug, string id) => BenenneUmAsync(kontext, slug, id, zugang, umbenennen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Benennt eine Spalte um, als Administrator (auch mit Key). Die Spalte behält ihre Kennung.")
            .BeschreibeKoerper<Nameneingabe>().Produces<Namensantwort>()
            .Fehler(400, UngueltigeForm + " | " + UngueltigeId + " | " + Namensfehler).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten)
            .Fehler(404, BoardUnbekannt + " | " + SpalteUnbekannt).Fehler(409, "spalte.name-vergeben").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapPut(Einzeln + "/stelle", (HttpContext kontext, string slug, string id) => OrdneAsync(kontext, slug, id, zugang, ordnen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Ordnet eine Spalte an eine Stelle (ab 0, ohne die bewegte Spalte gezählt; mehr als die Zahl der übrigen heißt ans Ende), als Administrator (auch mit Key).")
            .BeschreibeKoerper<Stelleneingabe>().Produces<Stellenantwort>()
            .Fehler(400, UngueltigeForm + " | " + UngueltigeId + " | " + UngueltigerIndex).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten)
            .Fehler(404, BoardUnbekannt + " | " + SpalteUnbekannt).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapPatch(Einzeln + "/einstellungen", (HttpContext kontext, string slug, string id) => StelleEinAsync(kontext, slug, id, zugang, einstellen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Ändert die genannten Einstellungen einer Spalte (wipGrenze 1 bis 9999, notiz bis 200 Zeichen, farbe aus der Palette, eigentuemer human, datumstrenner; mindestens ein Feld); "
                + "ein fehlendes Feld bleibt, null setzt zurück (nicht datumstrenner), als Administrator (auch mit Key). Antwortet mit dem ganzen Stand.")
            .BeschreibeKoerper<Einstellungseingabe>().Produces<Einstellungsantwort>()
            .Fehler(400, UngueltigeForm + " | " + UngueltigeId + " | " + Einstellungsfehler).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten + " | " + SitzungErforderlich)
            .Fehler(404, BoardUnbekannt + " | " + SpalteUnbekannt).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapDelete(Einzeln, (HttpContext kontext, string slug, string id) => EntferneAsync(kontext, slug, id, zugang, entfernen)).Wirkung(Wirkungen.BoardAdministrator).AuchMitKey()
            .Beschreibe("Entfernt eine Spalte ohne Karten (archivierte zählen mit) weich, als Administrator (auch mit Key). Der Weg liest keinen Körper.")
            .Produces(204).Produces<Spaltenkonflikt>(409)
            .Fehler(400, UngueltigeId).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt + " | " + SpalteUnbekannt)
            .Fehler(409, "spalte.nicht-leer | spalte.letzte | spalte.in-verwendung");
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, string slug, Spaltenzugang zugang, SpalteAnlegen anlegen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Spaltenzugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        using var dokument = koerper.Dokument!;
        var name = Jsonanfrage.Textfeld(dokument, "name");
        if (name is null)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var hatIndex = dokument.RootElement.TryGetProperty("index", out var roherIndex);
        int? index = null;
        if (hatIndex)
        {
            index = LiesIndex(roherIndex);
            if (index is null)
            {
                return WeiseAb(kontext, 400, UngueltigerIndex, erlaubt.BoardId);
            }
        }

        var ergebnis = await anlegen.AusfuehrenAsync(benutzer, erlaubt, name, index, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> BenenneUmAsync(HttpContext kontext, string slug, string id, Spaltenzugang zugang, SpalteUmbenennen umbenennen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var spalte = Spaltennummer.Lies(id);
        if (spalte is null)
        {
            return WeiseAb(kontext, 400, UngueltigeId);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Spaltenzugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        using var dokument = koerper.Dokument!;
        var name = Jsonanfrage.Textfeld(dokument, "name");
        if (name is null)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var ergebnis = await umbenennen.AusfuehrenAsync(benutzer, erlaubt, spalte.Value, name, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> OrdneAsync(HttpContext kontext, string slug, string id, Spaltenzugang zugang, SpalteOrdnen ordnen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var spalte = Spaltennummer.Lies(id);
        if (spalte is null)
        {
            return WeiseAb(kontext, 400, UngueltigeId);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Spaltenzugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        using var dokument = koerper.Dokument!;
        var hatIndex = dokument.RootElement.TryGetProperty("index", out var roherIndex);
        var index = hatIndex ? LiesIndex(roherIndex) : null;
        if (index is null)
        {
            return WeiseAb(kontext, 400, UngueltigerIndex, erlaubt.BoardId);
        }

        var ergebnis = await ordnen.AusfuehrenAsync(benutzer, erlaubt, spalte.Value, index.Value, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> EntferneAsync(HttpContext kontext, string slug, string id, Spaltenzugang zugang, SpalteEntfernen entfernen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var spalte = Spaltennummer.Lies(id);
        if (spalte is null)
        {
            return WeiseAb(kontext, 400, UngueltigeId);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Spaltenzugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var ergebnis = await entfernen.AusfuehrenAsync(benutzer, erlaubt, spalte.Value, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static async Task<IResult> StelleEinAsync(HttpContext kontext, string slug, string id, Spaltenzugang zugang, SpalteEinstellen einstellen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var spalte = Spaltennummer.Lies(id);
        if (spalte is null)
        {
            return WeiseAb(kontext, 400, UngueltigeId);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Spaltenzugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var koerper = await LiesKoerperAsync(kontext, erlaubt.BoardId, HoechstgroesseDerEinstellungenInByte);
        if (koerper.Abweisung is not null)
        {
            return koerper.Abweisung;
        }

        using var dokument = koerper.Dokument!;
        var eingabe = Spalteneinstellungseingabe.Lies(dokument.RootElement);
        if (eingabe is Spalteneinstellungseingabe.Abgewiesen abgewiesen)
        {
            return WeiseAb(kontext, 400, abgewiesen.Fehlercode, erlaubt.BoardId);
        }

        var ergebnis = await einstellen.AusfuehrenAsync(benutzer, erlaubt, spalte.Value, ((Spalteneinstellungseingabe.Aenderung)eingabe).Wert, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    // Typ, Größe und Form des Körpers in dieser Reihenfolge, erst nach dem Recht.
    private static async Task<Koerper> LiesKoerperAsync(HttpContext kontext, int boardId, int hoechstgroesseInByte = HoechstgroesseInByte)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Koerper.Mit(WeiseAb(kontext, 415, "anfrage.kein-json", boardId));
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, hoechstgroesseInByte);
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

    // Nur eine ganze JSON-Zahl ohne Bruch, Exponent und Vorzeichen im Bereich von int (ADR-0078 Entscheidung 3); Text, true, null, Objekte sind ungültig.
    private static int? LiesIndex(JsonElement roh)
    {
        var istZahl = roh.ValueKind == JsonValueKind.Number;
        if (!istZahl)
        {
            return null;
        }

        return Spaltenindex.Lies(roh.GetRawText());
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Spaltenergebnis ergebnis)
    {
        switch (ergebnis)
        {
            case Spaltenergebnis.Angelegt angelegt:
                Log.Information("spalte.angelegt boardId={BoardId} spalteId={SpalteId} benutzerId={BenutzerId}", angelegt.BoardId, angelegt.SpalteId, benutzerId);
                return Results.Json(new Anlageantwort(angelegt.SpalteId, angelegt.Name, angelegt.Index), statusCode: StatusCodes.Status201Created);
            case Spaltenergebnis.Umbenannt umbenannt:
                Log.Information("spalte.umbenannt boardId={BoardId} spalteId={SpalteId} benutzerId={BenutzerId}", umbenannt.BoardId, umbenannt.SpalteId, benutzerId);
                return Results.Ok(new Namensantwort(umbenannt.SpalteId, umbenannt.Name));
            case Spaltenergebnis.NameUnveraendert unveraendert:
                return Results.Ok(new Namensantwort(unveraendert.SpalteId, unveraendert.Name));
            case Spaltenergebnis.Geordnet geordnet:
                Log.Information("spalte.geordnet boardId={BoardId} spalteId={SpalteId} benutzerId={BenutzerId}", geordnet.BoardId, geordnet.SpalteId, benutzerId);
                return Results.Ok(new Stellenantwort(geordnet.SpalteId, geordnet.Index));
            case Spaltenergebnis.StelleUnveraendert unveraendert:
                return Results.Ok(new Stellenantwort(unveraendert.SpalteId, unveraendert.Index));
            case Spaltenergebnis.Eingestellt eingestellt:
                Log.Information("spalte.eingestellt boardId={BoardId} spalteId={SpalteId} benutzerId={BenutzerId} felder={Felder}", eingestellt.BoardId, eingestellt.SpalteId, benutzerId,
                    string.Join(',', eingestellt.Felder));
                return Results.Ok(new Einstellungsantwort(eingestellt.SpalteId, Spalteneinstellungsantwort.Aus(eingestellt.Stand)));
            case Spaltenergebnis.EinstellungUnveraendert unveraendert:
                return Results.Ok(new Einstellungsantwort(unveraendert.SpalteId, Spalteneinstellungsantwort.Aus(unveraendert.Stand)));
            case Spaltenergebnis.Entfernt entfernt:
                Log.Information("spalte.entfernt boardId={BoardId} spalteId={SpalteId} benutzerId={BenutzerId}", entfernt.BoardId, entfernt.SpalteId, benutzerId);
                return Results.NoContent();
            default:
                return WeiseAbNachErgebnis(kontext, ergebnis);
        }
    }

    private static IResult WeiseAbNachErgebnis(HttpContext kontext, Spaltenergebnis ergebnis) => ergebnis switch
    {
        Spaltenergebnis.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Spaltenergebnis.SitzungUngueltig => WeiseAb(kontext, 401, "anmeldung.erforderlich"),
        Spaltenergebnis.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Spaltenergebnis.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        Spaltenergebnis.SpalteUnbekannt unbekannt => WeiseAb(kontext, 404, SpalteUnbekannt, unbekannt.BoardId),
        Spaltenergebnis.NameAbgewiesen name => WeiseAb(kontext, 400, Namenscode(name.Grund), name.BoardId),
        Spaltenergebnis.NameVergeben vergeben => WeiseAb(kontext, 409, "spalte.name-vergeben", vergeben.BoardId),
        Spaltenergebnis.ZuViele zuViele => WeiseAb(kontext, 409, "spalte.zu-viele", zuViele.BoardId),
        Spaltenergebnis.NichtLeer nichtLeer => WeiseAbMitKarten(kontext, nichtLeer),
        Spaltenergebnis.Letzte letzte => WeiseAb(kontext, 409, "spalte.letzte", letzte.BoardId),
        Spaltenergebnis.InVerwendung verwendet => WeiseAb(kontext, 409, "spalte.in-verwendung", verwendet.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Spaltenhandlung ist unbekannt.")
    };

    private static IResult WeiseAbNachZugriff(HttpContext kontext, Spaltenzugriff zugriff) => zugriff switch
    {
        Spaltenzugriff.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Spaltenzugriff.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Spaltenzugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung der Spaltenhandlung ist unbekannt.")
    };

    private static string Namenscode(Spaltennamengrund grund) => grund switch
    {
        Spaltennamengrund.Leer => "spalte.name-leer",
        Spaltennamengrund.ZuLang => "spalte.name-zu-lang",
        Spaltennamengrund.Ungueltig => "spalte.name-ungueltig",
        _ => throw new ArgumentOutOfRangeException(nameof(grund), grund, "Unbekannter Grund für einen ungültigen Spaltennamen.")
    };

    // Die Zahl der Plätze nennt nur, wer die Spalte einrichten darf: die Vorprüfung hat Recht und Board schon geklärt.
    private static IResult WeiseAbMitKarten(HttpContext kontext, Spaltenergebnis.NichtLeer nichtLeer)
    {
        var grund = Abweisung.Merke(kontext, "spalte.nicht-leer").Fehler;
        Protokolliere(grund, nichtLeer.BoardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(new Spaltenkonflikt(grund, nichtLeer.Karten), statusCode: StatusCodes.Status409Conflict);
    }

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        var antwort = Abweisung.Merke(kontext, grund);
        Protokolliere(grund, boardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(antwort, statusCode: status);
    }

    private static void Protokolliere(string grund, int? boardId)
    {
        if (boardId is int id)
        {
            Log.Information("board.spalten-abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.spalten-abgewiesen grund={Grund}", grund);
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

    internal sealed record Anlageeingabe([property: System.Text.Json.Serialization.JsonRequired] string Name, int? Index = null);

    internal sealed record Nameneingabe([property: System.Text.Json.Serialization.JsonRequired] string Name);

    internal sealed record Stelleneingabe([property: System.Text.Json.Serialization.JsonRequired] int Index);

    // Die Beschreibung des Körpers für die Wegliste: kein Feld ist Pflicht (mindestens eines gehört dazu), jedes außer datumstrenner darf null sein (zurücksetzen).
    internal sealed record Einstellungseingabe(int? WipGrenze = null, string? Notiz = null, string? Farbe = null, string? Eigentuemer = null, bool? Datumstrenner = null);

    internal sealed record Einstellungsantwort(int Id, Spalteneinstellungsantwort Einstellungen);

    internal sealed record Anlageantwort(int Id, string Name, int Index);

    internal sealed record Namensantwort(int Id, string Name);

    internal sealed record Stellenantwort(int Id, int Index);

    internal sealed record Spaltenkonflikt([property: System.Text.Json.Serialization.JsonRequired] string Fehler, [property: System.Text.Json.Serialization.JsonRequired] int Karten);
}
