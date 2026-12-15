using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core.Features;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00153): PATCH /api/aufgaben ändert die Felder von 1 bis 5000 Aufgaben in einer Transaktion. Reihenfolge nach ADR-0098 Entscheidung 4: 401 (Pflicht der
// Anmeldung), 415, 413 (vor dem Lesen, mit der Angabe des Clients und beim Lesen), Mindestrate, dann der Interactor mit UTF-8, Zählung und Form. Das Protokoll nennt Art,
// Zahlen und Index, nie einen Wert aus dem Körper.
internal static class Aufgabensammelendpunkt
{
    private const string Pfad = "/api/aufgaben";

    // Mindestrate dieses Wegs (Entscheidung 2): 64 KiB/s nach 10 s Karenz. Ein 8-MiB-Körper darf so höchstens gut zwei Minuten dauern; ein Körper im Schneckentempo bindet
    // keinen Puffer und keine Verbindung länger.
    private const double MindestrateInByteJeSekunde = 64 * 1024;
    private static readonly TimeSpan Karenz = TimeSpan.FromSeconds(10);

    public static void Bilde(IEndpointRouteBuilder app, AufgabenGesammeltAendern aendern)
    {
        Func<HttpContext, Task<IResult>> aendereAufgaben = kontext => AendereAsync(kontext, aendern);
        app.MapPatch(Pfad, aendereAufgaben).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey()
            .Beschreibe("Ändert Felder von 1 bis 5000 Aufgaben in einer Transaktion: alles oder nichts, je Eintrag wie der Einzelweg. Fehler tragen den Index des Eintrags.")
            .BeschreibeKoerper<Sammeleingabe>().Produces<Sammelantwort>()
            .Fehler(400, "sammel.leer | sammel.zu-gross | sammel.doppelt | aufgabe.ungueltig | anfrage.ungueltig | beschreibung.ungueltig | beschreibung.zu-lang "
                + "| version.ungueltig | titel.ungueltig | klasse.unbekannt | labels.ungueltig | faellig.ungueltig")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden").Fehler(409, "aufgabe.veraltet")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, AufgabenGesammeltAendern aendern)
    {
        var anfrage = kontext.Request;
        var istJson = Jsonanfrage.IstJson(anfrage.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json");
        }

        // HTTP/1.x: Kestrel erzwingt die Mindestrate je Anfrage. HTTP/2 kennt sie nicht (der Setter wirft NotSupportedException, Befund B1): dort gilt dieselbe Rate als
        // Gesamtfrist für das Lesen des Körpers.
        var istHttp1 = HttpProtocol.IsHttp10(anfrage.Protocol) || HttpProtocol.IsHttp11(anfrage.Protocol);
        if (istHttp1)
        {
            VerlangeMindestrate(kontext);
        }

        using var lesefrist = CancellationTokenSource.CreateLinkedTokenSource(kontext.RequestAborted);
        if (!istHttp1)
        {
            lesefrist.CancelAfter(Lesefrist(anfrage.ContentLength));
        }

        var bytes = await LiesKoerperAsync(kontext, lesefrist);
        if (bytes is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, bytes, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    // Was die Mindestrate nach der Karenz für den Körper erlaubt: die angekündigte Länge (höchstens die Körpergrenze) durch die Rate, plus Karenz.
    internal static TimeSpan Lesefrist(long? angekuendigteLaenge)
    {
        var laenge = Math.Min(angekuendigteLaenge ?? Sammelgrenze.HoechstensKoerperInByte, Sammelgrenze.HoechstensKoerperInByte);
        return Karenz + TimeSpan.FromSeconds(laenge / MindestrateInByteJeSekunde);
    }

    private static async Task<byte[]?> LiesKoerperAsync(HttpContext kontext, CancellationTokenSource lesefrist)
    {
        try
        {
            return await Jsonanfrage.LiesWachsendAsync(kontext.Request, lesefrist.Token, Sammelgrenze.HoechstensKoerperInByte);
        }
        catch (OperationCanceledException fehler) when (lesefrist.IsCancellationRequested && !kontext.RequestAborted.IsCancellationRequested)
        {
            // Die Frist ist abgelaufen, der Client ist noch da: dieselbe Antwort wie bei unterschrittener Mindestrate (408 anfrage.zu-langsam).
            throw new Koerperlesefehler(Lesefehlerart.ZuLangsam, fehler);
        }
    }

    private static void VerlangeMindestrate(HttpContext kontext)
    {
        var rate = kontext.Features.Get<IHttpMinRequestBodyDataRateFeature>();
        if (rate is not null)
        {
            rate.MinDataRate = new MinDataRate(MindestrateInByteJeSekunde, Karenz);
        }
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Sammelaenderungsergebnis ergebnis) => ergebnis switch
    {
        Sammelaenderungsergebnis.Geaendert geaendert => AntworteGeschrieben(kontext, benutzer, geaendert.Zeilen, "geaendert"),
        Sammelaenderungsergebnis.Unveraendert unveraendert => AntworteGeschrieben(kontext, benutzer, unveraendert.Zeilen, "unveraendert"),
        Sammelaenderungsergebnis.AnfrageUngueltig => WeiseAb(kontext, 400, "anfrage.ungueltig"),
        Sammelaenderungsergebnis.ZuViele => WeiseAb(kontext, 400, "sammel.zu-gross"),
        Sammelaenderungsergebnis.Leer => WeiseAb(kontext, 400, "sammel.leer"),
        Sammelaenderungsergebnis.Doppelt doppelt => WeiseAb(kontext, 400, "sammel.doppelt", doppelt.Eintrag),
        Sammelaenderungsergebnis.EintragUngueltig ungueltig => WeiseAb(kontext, 400, ungueltig.Code, ungueltig.Eintrag),
        Sammelaenderungsergebnis.KlasseUnbekannt unbekannt => WeiseAb(kontext, 400, "klasse.unbekannt", unbekannt.Eintrag),
        Sammelaenderungsergebnis.EintragNichtGefunden fehlt => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden", fehlt.Eintrag),
        Sammelaenderungsergebnis.EintragOhneRecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Eintrag),
        Sammelaenderungsergebnis.EintragVeraltet veraltet => WeiseAb(kontext, 409, "aufgabe.veraltet", veraltet.Eintrag),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern vieler Aufgaben.")
    };

    private static IResult AntworteGeschrieben(HttpContext kontext, AngemeldeterBenutzer benutzer, IReadOnlyList<Sammelzeile> zeilen, string art)
    {
        var geaendert = zeilen.Count(zeile => zeile.Geaendert);
        Log.Information("sammel.geschrieben art={Art} eintraege={Eintraege} geaendert={Geaendert} benutzerId={BenutzerId}", art, zeilen.Count, geaendert, benutzer.Id);
        kontext.Response.Headers.CacheControl = "no-store";
        var aufgaben = zeilen.Select(zeile => new Sammelantwortzeile(zeile.Aufgabe.ToString("D"), zeile.Version, zeile.Geaendert)).ToList();
        return Results.Json(new Sammelantwort(aufgaben));
    }

    // Der Index gehört dem Eintrag (E1): nur Fehler eines Eintrags tragen ihn, die der Wurzel nie. Das Protokoll nennt Grund und Index, nie einen Wert.
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? eintrag = null)
    {
        Log.Information("sammel.abgewiesen grund={Grund} eintrag={Eintrag}", grund, eintrag);
        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        var fehler = Abweisung.Merke(kontext, grund);
        if (eintrag is int index)
        {
            return Results.Json(new Eintragsfehler(fehler.Fehler, index), statusCode: status);
        }

        return Results.Json(fehler, statusCode: status);
    }

    private sealed record Sammeleingabe(Sammeleintragseingabe[] Aenderungen);

    private sealed record Sammeleintragseingabe(Guid Aufgabe, int? Version = null, string? Titel = null, string? Beschreibung = null, string? Klasse = null,
        string[]? Labels = null, string? Faellig = null);

    private sealed record Sammelantwort([property: System.Text.Json.Serialization.JsonPropertyName("aufgaben")] IReadOnlyList<Sammelantwortzeile> Aufgaben);

    private sealed record Sammelantwortzeile(string Aufgabe, int Version, bool Geaendert);

    internal sealed record Eintragsfehler([property: System.Text.Json.Serialization.JsonRequired] string Fehler, [property: System.Text.Json.Serialization.JsonRequired] int Eintrag);
}
