using System.Text.Unicode;
using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00099): mit Sitzung oder Key (I0031, kein .AuchBeiPasswortpflicht()); Reihenfolge nach E1 der
// Angriffsmatrix I0105: Kennungsform vor Inhaltstyp vor Größe vor Form vor Textregel, alles vor der Datenbank. Kein Weg ändert oder
// löscht einen Kommentar. Das Protokoll nennt Aufgabe, Kommentar-Id und Länge, nie den Text.
internal static class Kommentarendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/kommentare";
    private const int HoechstgroesseInByte = 256 * 1024;
    private const string GrundNichtGefunden = "aufgabe.nicht-gefunden";
    // nachgetragen=0|1, nie der Zeitwert und nie der Text (ADR-0080 Festlegung 11).
    private const string Angehaengt = "kommentar.angehaengt aufgabeId={AufgabeId} kommentarId={KommentarId} laenge={Laenge} benutzerId={BenutzerId} nachgetragen={Nachgetragen}";
    private const string Gelesen = "kommentare.gelesen benutzerId={BenutzerId} aufgabeId={AufgabeId} ergebnis={Ergebnis} anzahl={Anzahl} abfragen={Abfragen}";

    public static void Bilde(IEndpointRouteBuilder app, Kommentieren kommentieren, KommentareLesen lesen)
    {
        Func<HttpContext, string, Task<IResult>> haengeAn = (kontext, guid) => HaengeAnAsync(kontext, guid, kommentieren);
        Func<HttpContext, string, Task<IResult>> liesSeite = (kontext, guid) => LiesAsync(kontext, guid, lesen);
        app.MapPost(Pfad, haengeAn).Wirkung(Wirkungen.AufgabeBearbeitenMitNachtrag).AuchMitKey()
            .Beschreibe("Hängt einen Kommentar (Markdown, höchstens 20 000 Zeichen, nicht nur Leerraum) an eine Aufgabe; Person und Schreibzeit kommen "
                + "aus Sitzung und Server. Optional trägt `zeitpunkt` (RFC 3339 mit Versatz) einen Kommentar zu einem früheren Zeitpunkt nach, nur für einen "
                + "Administrator eines sichtbaren Boards der Aufgabe: der Zeitpunkt darf nicht vor der Anlage der Aufgabe liegen — die Aufgabe zuerst mit ihrem "
                + "Zeitpunkt anlegen —, die Schreibzeit bleibt daneben, der Kommentar trägt `nachgetragen: true` und steht in der Eingangsreihenfolge. "
                + "Ein Kommentar ändert den Stand der Aufgabe nicht und lässt sich weder ändern noch löschen.")
            .BeschreibeKoerper<Kommentareingabe>().Produces<Kommentarantwort>(StatusCodes.Status201Created)
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | kommentar.leer | kommentar.zu-lang | kommentar.ungueltig"
                + " | zeitpunkt.ungueltig | zeitpunkt.zukunft | zeitpunkt.zu-frueh")
            .Fehler(403, "recht.fehlt | zeitpunkt.recht-fehlt").Fehler(404, GrundNichtGefunden).Fehler(409, "zeitpunkt.vor-verlauf")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapGet(Pfad, liesSeite).Wirkung(Wirkungen.AufgabeLesen).AuchMitKey()
            .Beschreibe("Liest die Kommentare einer Aufgabe seitenweise: ohne frueher die neuesten limit (Vorgabe 50, 1–200) in Eingangsreihenfolge; "
                + "frueher aus der Antwort liefert die Seite davor und fehlt auf der ältesten.")
            .Produces<Kommentarseitenantwort>().Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig").Fehler(404, GrundNichtGefunden);
    }

    private static async Task<IResult> HaengeAnAsync(HttpContext kontext, string guid, Kommentieren kommentieren)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var anfrage = kontext.Request;
        var istJson = Jsonanfrage.IstJson(anfrage.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json");
        }

        var bytes = await Jsonanfrage.LiesBegrenztAsync(anfrage, kontext.RequestAborted, HoechstgroesseInByte);

        if (bytes is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        var istUtf8 = Utf8.IsValid(bytes);
        if (!istUtf8)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        var gelesen = Kommentaranfrageleser.Lies(bytes);
        if (gelesen.Grund is string grund)
        {
            return WeiseAb(kontext, 400, grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await kommentieren.AusfuehrenAsync(benutzer, kennung, gelesen.Text!, gelesen.Wunsch, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Kommentarergebnis ergebnis) => ergebnis switch
    {
        Kommentarergebnis.KommentarAngehaengt angehaengt => AntworteAngehaengt(benutzer, angehaengt),
        Kommentarergebnis.KommentarAbgewiesen ungueltig => WeiseAb(kontext, 400, Grundtext(ungueltig.Grund)),
        Kommentarergebnis.KommentarOhneSichtbareAufgabe => WeiseAb(kontext, 404, GrundNichtGefunden),
        Kommentarergebnis.OhneBearbeitungsrecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Kennung),
        Kommentarergebnis.OhneNachtragsrecht ohneRecht => WeiseAb(kontext, 403, Nachtragscodes.RechtFehlt, ohneRecht.Kennung),
        Kommentarergebnis.ZeitpunktAbgewiesen abgewiesen => WeiseAb(kontext, 400, abgewiesen.Grund, abgewiesen.Kennung),
        Kommentarergebnis.ZeitpunktVorDerAnlage vorDerAnlage => WeiseAb(kontext, 409, Nachtragscodes.VorVerlauf, vorDerAnlage.Kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Anhängen eines Kommentars.")
    };

    private static string Grundtext(Kommentargrund grund) => grund switch
    {
        Kommentargrund.Leer => "kommentar.leer",
        Kommentargrund.ZuLang => "kommentar.zu-lang",
        Kommentargrund.Ungueltig => "kommentar.ungueltig",
        _ => throw new InvalidOperationException("Unbekannter Grund eines ungültigen Kommentars.")
    };

    private static IResult AntworteAngehaengt(AngemeldeterBenutzer benutzer, Kommentarergebnis.KommentarAngehaengt angehaengt)
    {
        Log.Information(Angehaengt, angehaengt.Kennung.Text, angehaengt.Kommentar.Id, angehaengt.Laenge, benutzer.Id, angehaengt.Kommentar.Zeit.Nachgetragen ? 1 : 0);
        return Results.Json(Kommentarantwort.Aus(angehaengt.Kommentar), statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string guid, KommentareLesen lesen)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var wahl = Kommentarabfrageleser.Lies(kontext.Request.Query);
        if (wahl is null)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, kennung, wahl, kontext.RequestAborted);
        return ergebnis switch
        {
            Kommentarleseergebnis.KommentarseiteGelesen gelesen => AntworteMitSeite(benutzer, gelesen),
            Kommentarleseergebnis.KommentareOhneSichtbareAufgabe nichtGefunden => AntworteNichtGefunden(kontext, benutzer, nichtGefunden),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens von Kommentaren ist unbekannt.")
        };
    }

    private static IResult AntworteMitSeite(AngemeldeterBenutzer benutzer, Kommentarleseergebnis.KommentarseiteGelesen gelesen)
    {
        Log.Information(Gelesen, benutzer.Id, gelesen.Kennung.Text, "gelesen", gelesen.Seite.Kommentare.Kommentaranzahl, gelesen.Lesemass.Abfragen);
        return Results.Ok(Kommentarseitenantwort.Aus(gelesen.Seite));
    }

    private static IResult AntworteNichtGefunden(HttpContext kontext, AngemeldeterBenutzer benutzer, Kommentarleseergebnis.KommentareOhneSichtbareAufgabe nichtGefunden)
    {
        Log.Information(Gelesen, benutzer.Id, nichtGefunden.Kennung.Text, "nicht-gefunden", 0, nichtGefunden.Lesemass.Abfragen);
        return Results.Json(Abweisung.Merke(kontext, GrundNichtGefunden), statusCode: StatusCodes.Status404NotFound);
    }

    // Die Kennung steht nur in der Zeile, wenn der Benutzer die Aufgabe sehen darf.
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, Aufgabenkennung? sichtbar = null)
    {
        if (sichtbar is not null)
        {
            Log.Information("kommentar.abgewiesen grund={Grund} aufgabeId={AufgabeId}", grund, sichtbar.Text);
        }
        else
        {
            Log.Information("kommentar.abgewiesen grund={Grund}", grund);
        }

        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Kommentareingabe(string Text, string? Zeitpunkt = null);
}
