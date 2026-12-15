using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;
using Serilog.Events;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter: liest den Rumpf in eine Aufgabenanfrage, ruft den Interactor und bildet sein Ergebnis auf Status und Rumpf ab.
// Das Protokoll nennt Board, Aufgabe und Ergebnis, nie den Titel und nie den Schlüssel `key` (nur seine Länge).
internal static class Aufgabenendpunkt
{
    private const string Pfad = "/api/aufgaben";
    private const string Abgewiesen = "aufgabe.abgewiesen benutzerId={BenutzerId} grund={Grund} boardId={BoardId} aufgabeId={AufgabeId}";
    private const string NachgetragenZeile = "aufgabe.nachgetragen benutzerId={BenutzerId} boardId={BoardId} aufgabeId={AufgabeId} art={Art}";
    private const string AngelegtZeile = "aufgabe.angelegt benutzerId={BenutzerId} aufgabeId={AufgabeId} boardId={BoardId} spalteId={SpalteId} nummer={Nummer}";
    private const string AngelegtMitSchluesselZeile = AngelegtZeile + " schluesselLaenge={SchluesselLaenge}";
    private const string SchluesselGetroffenZeile = "aufgabe.schluessel-getroffen benutzerId={BenutzerId} boardId={BoardId} aufgabeId={AufgabeId} wiedergeoeffnet={Wiedergeoeffnet}";
    // Das Wiederöffnen archivierter Karten gehört zu F0119; bis dahin trifft ein Schlüssel nie eine archivierte Karte.
    private const string NichtWiedergeoeffnet = "nein";
    private const string SchluesselWettlaufZeile = "aufgabe.schluessel-wettlauf benutzerId={BenutzerId} boardId={BoardId}";
    private const string KeinBoard = "keines";
    private const string KeineAufgabe = "keine";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeAnlegen aufgabeAnlegen)
    {
        Func<HttpContext, Task<IResult>> handler = kontext => LegeAnAsync(kontext, aufgabeAnlegen);
        app.MapPost(Pfad, handler).Wirkung(Wirkungen.BoardBearbeitenMitNachtrag).AuchMitKey().Beschreibe("Legt eine Aufgabe in einem bearbeitbaren Board an. Mit key (Text, höchstens 128 Zeichen, je Board eindeutig) wiederholt man gefahrlos: Trägt schon eine Karte des Boards diesen Schlüssel, antwortet 200 mit ihrem gespeicherten Stand und nichts wird geschrieben.")
            .BeschreibeKoerper<Aufgabeneingabe>().Produces<Aufgabenantwort>(201).Produces<Aufgabenantwort>(200)
            .Fehler(400, "anfrage.ungueltig | titel.ungueltig | board.fehlt | spalte.ungueltig | zustaendige.ungueltig | zustaendige.unbekannt | zustaendige.stillgelegt"
                + " | zeitpunkt.ungueltig | zeitpunkt.zukunft | zeitpunkt.zu-frueh | key.ungueltig | klasse.unbekannt | labels.ungueltig | faellig.ungueltig | herkunft.ungueltig"
                + " | herkunft.anwendung-unbekannt | herkunft.zu-viele | schnelleingabe.zu-lang")
            .Fehler(403, "recht.fehlt | zeitpunkt.recht-fehlt").Fehler(404, "board.nicht-gefunden")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, AufgabeAnlegen aufgabeAnlegen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Weise(kontext, benutzer, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Weise(kontext, benutzer, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        var gelesen = LiesAnfrage(inhalt);
        if (gelesen.Fehler is not null)
        {
            return Weise(kontext, benutzer, StatusCodes.Status400BadRequest, gelesen.Fehler);
        }

        var ergebnis = await aufgabeAnlegen.AusfuehrenAsync(benutzer, gelesen.Anfrage!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static Lesung LiesAnfrage(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjektMitNachtrag(inhalt);
        if (dokument is null)
        {
            return Lesung.Mit("anfrage.ungueltig");
        }

        var zustaendige = LiesZustaendige(dokument.RootElement);
        if (zustaendige.IstUnlesbar)
        {
            return Lesung.Mit("zustaendige.ungueltig");
        }

        var spalte = LiesSpalte(dokument.RootElement);
        if (spalte.IstUnlesbar)
        {
            return Lesung.Mit("spalte.ungueltig");
        }

        var schluessel = LiesSchluessel(dokument.RootElement);
        if (schluessel.IstUnlesbar)
        {
            return Lesung.Mit("key.ungueltig");
        }

        var nachtrag = Nachtragswunsch.Lies(dokument.RootElement);
        if (nachtrag is Nachtragslesung.Ungueltig)
        {
            return Lesung.Mit(Nachtragscodes.Ungueltig);
        }

        var wunsch = (nachtrag as Nachtragslesung.Gelesen)?.Wunsch;
        var titel = Jsonanfrage.Textfeld(dokument, "titel");
        var board = Jsonanfrage.Textfeld(dokument, "board");
        var felder = Anlagefeldleser.Lies(dokument.RootElement);
        return new Lesung(new Aufgabenanfrage(titel, board, zustaendige.Kuerzel, spalte.Id, wunsch, schluessel.Text, felder), null);
    }

    // `key` fehlt oder ist null: ohne Schlüssel anlegen; ein Text geht an den Interactor (Form nach dem Recht); jeder andere Typ ist ungültig, bevor das Board eine Rolle spielt.
    private static (bool IstUnlesbar, string? Text) LiesSchluessel(JsonElement wurzel)
    {
        var fehlt = !wurzel.TryGetProperty("key", out var feld) || feld.ValueKind == JsonValueKind.Null;
        if (fehlt)
        {
            return (false, null);
        }

        var istText = feld.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return (true, null);
        }

        return (false, feld.GetString());
    }

    private static (bool IstUnlesbar, IReadOnlyList<string>? Kuerzel) LiesZustaendige(JsonElement wurzel)
    {
        var fehlt = !wurzel.TryGetProperty("zustaendige", out var feld) || feld.ValueKind == JsonValueKind.Null;
        if (fehlt)
        {
            return (false, null);
        }

        if (feld.ValueKind != JsonValueKind.Array)
        {
            return (true, null);
        }

        var kuerzel = new List<string>();
        foreach (var eintrag in feld.EnumerateArray())
        {
            var istText = eintrag.ValueKind == JsonValueKind.String;
            if (!istText)
            {
                return (true, null);
            }

            kuerzel.Add(eintrag.GetString()!);
        }

        return (false, kuerzel);
    }

    private static (bool IstUnlesbar, int? Id) LiesSpalte(JsonElement wurzel)
    {
        var fehlt = !wurzel.TryGetProperty("spalte", out var feld) || feld.ValueKind == JsonValueKind.Null;
        if (fehlt)
        {
            return (false, null);
        }

        var istGanzzahl = feld.ValueKind == JsonValueKind.Number && feld.TryGetInt32(out _);
        if (!istGanzzahl)
        {
            return (true, null);
        }

        return (false, feld.GetInt32());
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenanlageergebnis ergebnis) => ergebnis switch
    {
        Aufgabenanlageergebnis.AufgabeAngelegt angelegt => AntworteMitAufgabe(benutzer, angelegt.Aufgabe),
        Aufgabenanlageergebnis.SchluesselGetroffen getroffen => AntworteMitKarteDesSchluessels(benutzer, getroffen),
        Aufgabenanlageergebnis.SchluesselAbgelehnt => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "key.ungueltig"),
        Aufgabenanlageergebnis.TitelAbgelehnt => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "titel.ungueltig"),
        Aufgabenanlageergebnis.ZustaendigeAbgelehnt => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "zustaendige.ungueltig"),
        Aufgabenanlageergebnis.OhneBoard => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "board.fehlt"),
        Aufgabenanlageergebnis.UnzulaessigeSpalte spalte => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "spalte.ungueltig", spalte.BoardId),
        Aufgabenanlageergebnis.UnbekannteZustaendige unbekannte => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, "zustaendige.unbekannt", unbekannte.BoardId),
        Aufgabenanlageergebnis.StillgelegteZustaendige stillgelegte => WeiseStillgelegteAb(kontext, benutzer, stillgelegte),
        Aufgabenanlageergebnis.FeldAbgelehnt feld => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, feld.Code, feld.BoardId),
        Aufgabenanlageergebnis.OhneNachtragsrecht ohneRecht => Weise(kontext, benutzer, StatusCodes.Status403Forbidden, Nachtragscodes.RechtFehlt, ohneRecht.BoardId),
        Aufgabenanlageergebnis.ZeitpunktAbgewiesen abgewiesen => Weise(kontext, benutzer, StatusCodes.Status400BadRequest, abgewiesen.Grund, abgewiesen.BoardId),
        Aufgabenanlageergebnis.OhneBearbeitungsrecht ohneRecht => Weise(kontext, benutzer, StatusCodes.Status403Forbidden, "recht.fehlt", ohneRecht.BoardId),
        Aufgabenanlageergebnis.OhneSichtbaresBoard => Weise(kontext, benutzer, StatusCodes.Status404NotFound, "board.nicht-gefunden"),
        _ => throw new InvalidOperationException("Der Ausgang des Anlegens einer Aufgabe ist unbekannt.")
    };

    private static IResult AntworteMitAufgabe(AngemeldeterBenutzer benutzer, AngelegteAufgabe aufgabe)
    {
        ProtokolliereAnlage(benutzer, aufgabe);
        if (aufgabe.Nachgetragen)
        {
            // Nie der Zeitwert (Angriffsmatrix I0041 H1): er ist Benutzereingabe.
            Log.Information(NachgetragenZeile, benutzer.Id, aufgabe.BoardId, aufgabe.Id, "aufgabe.angelegt");
        }

        return Results.Json(Aufgabenantwort.Aus(aufgabe), statusCode: StatusCodes.Status201Created);
    }

    // Ein Treffer ist ein Lesen: 200 mit dem gespeicherten Stand der Karte, nichts geschrieben; die Zeile nennt Benutzer, Board und Aufgabe, nie den Schlüssel.
    private static IResult AntworteMitKarteDesSchluessels(AngemeldeterBenutzer benutzer, Aufgabenanlageergebnis.SchluesselGetroffen getroffen)
    {
        var aufgabe = getroffen.Aufgabe;
        Log.Information(SchluesselGetroffenZeile, benutzer.Id, aufgabe.BoardId, aufgabe.Id, NichtWiedergeoeffnet);
        if (getroffen.NachWettlauf)
        {
            Log.Information(SchluesselWettlaufZeile, benutzer.Id, aufgabe.BoardId);
        }

        return Results.Json(Aufgabenantwort.Aus(aufgabe), statusCode: StatusCodes.Status200OK);
    }

    private static void ProtokolliereAnlage(AngemeldeterBenutzer benutzer, AngelegteAufgabe aufgabe)
    {
        if (aufgabe.Schluessel is null)
        {
            Log.Information(AngelegtZeile, benutzer.Id, aufgabe.Id, aufgabe.BoardId, aufgabe.SpalteId, aufgabe.Nummer);
            return;
        }

        // Nur die Länge in Codepunkten, nie der Wortlaut (Angriffsmatrix I0039 H1).
        var laenge = aufgabe.Schluessel.EnumerateRunes().Count();
        Log.Information(AngelegtMitSchluesselZeile, benutzer.Id, aufgabe.Id, aufgabe.BoardId, aufgabe.SpalteId, aufgabe.Nummer, laenge);
    }

    // Die Zeile nennt den Benutzer, das Board nur, wenn der Interactor es dem Menschen zugestanden hat (ID, nie Slug oder Titel), und die fehlende Aufgabe.
    // Eine übergroße Anfrage ist wie bei den anderen Endpunkten eine Warnung, jede andere Abweisung Information.
    private static IResult Weise(HttpContext kontext, AngemeldeterBenutzer benutzer, int status, string grund, int? boardId = null)
    {
        ProtokolliereAbweisung(benutzer, status, grund, boardId);
        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private static void ProtokolliereAbweisung(AngemeldeterBenutzer benutzer, int status, string grund, int? boardId)
    {
        object board = KeinBoard;
        if (boardId is int bekannt)
        {
            board = bekannt;
        }

        var stufe = LogEventLevel.Information;
        if (status == StatusCodes.Status413PayloadTooLarge)
        {
            stufe = LogEventLevel.Warning;
        }

        Log.Write(stufe, Abgewiesen, benutzer.Id, grund, board, KeineAufgabe);
    }

    // Die Antwort nennt genau die gesendeten, formgeprüften Kürzel in Eingabereihenfolge: kein Name, keine Id, kein Zustand anderer Personen.
    private static IResult WeiseStillgelegteAb(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenanlageergebnis.StillgelegteZustaendige stillgelegte)
    {
        const string grund = "zustaendige.stillgelegt";
        ProtokolliereAbweisung(benutzer, StatusCodes.Status400BadRequest, grund, stillgelegte.BoardId);
        Abweisung.Merke(kontext, grund);
        var kuerzel = new List<string>(stillgelegte.Kuerzel.Kuerzelanzahl);
        foreach (var eintrag in stillgelegte.Kuerzel)
        {
            kuerzel.Add(eintrag);
        }

        return Results.Json(new Stillgelegtenantwort(grund, kuerzel), statusCode: StatusCodes.Status400BadRequest);
    }

    private sealed record Stillgelegtenantwort(string Fehler, IReadOnlyList<string> Kuerzel);

    private sealed record Aufgabeneingabe([property: JsonRequired] string Titel, [property: JsonRequired] string Board,
        IReadOnlyList<string>? Zustaendige = null, int? Spalte = null, string? Zeitpunkt = null, string? Key = null, string? Klasse = null, IReadOnlyList<string>? Labels = null,
        string? Faellig = null, IReadOnlyList<string>? Herkunft = null, bool? Schnelleingabe = null);

    private sealed record Lesung(Aufgabenanfrage? Anfrage, string? Fehler)
    {
        public static Lesung Mit(string fehler) => new(null, fehler);
    }
}
