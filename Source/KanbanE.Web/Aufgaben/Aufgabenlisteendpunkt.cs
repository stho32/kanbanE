using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Liste;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Microsoft.AspNetCore.WebUtilities;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (ADR-0097): `GET /api/aufgaben` mit Sitzung oder Key. Die Namen der Abfrage werden dekodiert und genau (ordinal) gelesen — Request.Query führte BOARD und board
// schon vor der Prüfung zusammen —, die Form und alles Weitere entscheidet der Interactor. Verborgenes und Nichtvorhandenes antworten gleich. Das Protokoll nennt je Aufruf
// Benutzer, Zugang, die Namen der gesetzten Filter, limit, Zeilen und Abfragen, nie einen Wert des Aufrufers.
internal static class Aufgabenlisteendpunkt
{
    private const string Pfad = "/api/aufgaben";
    private const string Gelesen = "aufgaben.liste benutzerId={BenutzerId} zugang={Zugang} filter={Filter} limit={Limit} zeilen={Zeilen} abfragen={Abfragen}";
    private const string GrundFilter = "lesen.filter-ungueltig";
    private const string GrundLimit = "lesen.limit-ungueltig";
    private const string GrundCursor = "lesen.cursor-ungueltig";
    private const string GrundBoard = "board.nicht-gefunden";
    private const string GrundSpalte = "spalte.nicht-gefunden";

    public static void Bilde(IEndpointRouteBuilder app, AufgabenSeiteLesen lesen)
    {
        Func<HttpContext, Task<IResult>> liesListe = kontext => LiesAsync(kontext, lesen);
        app.MapGet(Pfad, liesListe).Wirkung(Wirkungen.Sichtbare).AuchMitKey()
            .Beschreibe("Liest die Aufgaben, die der Aufrufer sieht, neueste zuerst, seitenweise und gefiltert; jeder Name höchstens einmal.")
            .Abfrage("board", "Kennung eines Boards, das der Aufrufer sieht.")
            .Abfragezahl("spalte", "Id einer Spalte dieses Boards; nur zusammen mit board.")
            .Abfrage("klasse", "Schlüssel einer Klasse oder none für Aufgaben ohne Klasse.")
            .Abfrage("signal", "Schlüssel eines Signals oder any für Aufgaben mit mindestens einem Signal.")
            .Abfrage("zustaendige", "Kürzel einer Person, die zuständig ist.")
            .Abfrage("label", "Label, höchstens 100 Codepunkte, Groß und klein gleich.")
            .Abfrage("nach", "Cursor aus weiter der vorigen Seite.")
            .Abfragezahl("limit", "1 bis 200 Aufgaben je Seite (Vorgabe 50).")
            .Produces<Aufgabenlisteantwort>()
            .Fehler(400, "lesen.filter-ungueltig | lesen.limit-ungueltig | lesen.cursor-ungueltig")
            .Fehler(404, "board.nicht-gefunden | spalte.nicht-gefunden");
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, AufgabenSeiteLesen lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, Abfrage(kontext.Request.QueryString), kontext.RequestAborted);
        return ergebnis switch
        {
            Aufgabenseitenergebnis.Gelesen gelesen => Antworte(benutzer.Id, Anmeldepflicht.Zugangstext(benutzer.Zugang), gelesen),
            Aufgabenseitenergebnis.FormFalsch falsch => Abgewiesen(kontext, 400, GrundZu(falsch.Grund)),
            Aufgabenseitenergebnis.FilterwertUnbekannt => Abgewiesen(kontext, 400, GrundFilter),
            Aufgabenseitenergebnis.BoardUnbekannt => Abgewiesen(kontext, 404, GrundBoard),
            Aufgabenseitenergebnis.SpalteUnbekannt => Abgewiesen(kontext, 404, GrundSpalte),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens der Aufgabenliste ist unbekannt.")
        };
    }

    // Namen genau und ordinal; ein zweiter Name wird zum Mehrfachwert, ob der Wert gleich ist oder nicht.
    private static Dictionary<string, Abfragewert> Abfrage(QueryString query)
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal);
        foreach (var paar in new QueryStringEnumerable(query.Value))
        {
            var name = paar.DecodeName().ToString();
            if (!werte.TryAdd(name, new(paar.DecodeValue().ToString(), false)))
            {
                werte[name] = new(null, true);
            }
        }

        return werte;
    }

    private static string GrundZu(Aufgabenformgrund grund) => grund switch
    {
        Aufgabenformgrund.Filter => GrundFilter,
        Aufgabenformgrund.Cursor => GrundCursor,
        Aufgabenformgrund.Limit => GrundLimit,
        _ => throw new ArgumentOutOfRangeException(nameof(grund), grund, "Unbekannter Grund einer ungültigen Abfrage der Aufgabenliste.")
    };

    private static IResult Abgewiesen(HttpContext kontext, int status, string grund) =>
        Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);

    private static IResult Antworte(int benutzerId, string zugang, Aufgabenseitenergebnis.Gelesen gelesen)
    {
        var filter = string.Join(',', gelesen.Abfrage.Filternamen);
        Log.Information(Gelesen, benutzerId, zugang, filter, gelesen.Abfrage.Limit, gelesen.Seite.Aufgaben.Count, gelesen.Mass.Abfragen);
        return Results.Ok(Aufgabenlisteantwort.Aus(gelesen.Seite));
    }
}
