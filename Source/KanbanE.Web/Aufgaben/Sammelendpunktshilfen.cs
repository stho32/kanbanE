using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core.Features;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Was die Sammelwege (PATCH /api/aufgaben, POST /api/aufgaben/mehrere) am Adapter teilen (A00152, A00182; Vorschlag 6 des Architekten): die Reihenfolge der Tür — 415, Mindestrate,
// 413 vor dem Lesen und beim Lesen —, die Abweisung mit Index des Eintrags und ihr Protokoll. Die Zahlen stehen in `Sammelgrenze`, die Rate hier genau einmal.
internal static class Sammelendpunktshilfen
{
    // Mindestrate der Sammelwege (ADR-0098 Entscheidung 2): 64 KiB/s nach 10 s Karenz. Ein 8-MiB-Körper darf so höchstens gut zwei Minuten dauern; ein Körper im Schneckentempo bindet
    // keinen Puffer und keine Verbindung länger.
    private const double MindestrateInByteJeSekunde = 64 * 1024;
    private static readonly TimeSpan Karenz = TimeSpan.FromSeconds(10);

    // Der Körper des Aufrufs oder die Abweisung (415, 413): beides bevor eine Zeile gedeutet wird.
    public static async Task<(byte[]? Koerper, IResult? Abweisung)> LiesKoerperAsync(HttpContext kontext)
    {
        var anfrage = kontext.Request;
        var istJson = Jsonanfrage.IstJson(anfrage.ContentType);
        if (!istJson)
        {
            return (null, WeiseAb(kontext, 415, "anfrage.kein-json"));
        }

        // HTTP/1.x: Kestrel erzwingt die Mindestrate je Anfrage. HTTP/2 kennt sie nicht (der Setter wirft NotSupportedException, Befund B1): dort gilt dieselbe Rate als
        // Gesamtfrist für das Lesen des Körpers.
        var istHttp1 = HttpProtocol.IsHttp10(anfrage.Protocol) || HttpProtocol.IsHttp11(anfrage.Protocol);
        if (istHttp1)
        {
            VerlangeMindestrate(kontext);
        }

        TimeSpan? lesefrist = null;
        if (!istHttp1)
        {
            lesefrist = Lesefrist(anfrage.ContentLength);
        }

        var bytes = await Jsonanfrage.LiesWachsendAsync(anfrage, kontext.RequestAborted, Sammelgrenze.HoechstensKoerperInByte, lesefrist);
        if (bytes is null)
        {
            return (null, WeiseAb(kontext, 413, "anfrage.zu-gross"));
        }

        return (bytes, null);
    }

    // Der Index gehört dem Eintrag (E1): nur Fehler eines Eintrags tragen ihn, die der Wurzel nie. Das Protokoll nennt Grund und Index, nie einen Wert.
    public static IResult WeiseAb(HttpContext kontext, int status, string grund, int? eintrag = null)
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

    // Was die Mindestrate nach der Karenz für den Körper erlaubt: die angekündigte Länge (höchstens die Körpergrenze) durch die Rate, plus Karenz.
    private static TimeSpan Lesefrist(long? angekuendigteLaenge)
    {
        var laenge = Math.Min(angekuendigteLaenge ?? Sammelgrenze.HoechstensKoerperInByte, Sammelgrenze.HoechstensKoerperInByte);
        return Karenz + TimeSpan.FromSeconds(laenge / MindestrateInByteJeSekunde);
    }

    private static void VerlangeMindestrate(HttpContext kontext)
    {
        var rate = kontext.Features.Get<IHttpMinRequestBodyDataRateFeature>();
        if (rate is not null)
        {
            rate.MinDataRate = new MinDataRate(MindestrateInByteJeSekunde, Karenz);
        }
    }
}
