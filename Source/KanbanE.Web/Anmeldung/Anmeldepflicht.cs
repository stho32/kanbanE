using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Flut;
using KanbanE.BL.Wege;
using KanbanE.Web.Protokoll;
using Microsoft.Extensions.Primitives;
using Serilog;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldepflicht
{
    private const string Schluessel = "kanbanE.angemeldeter-benutzer";
    private const string Zutrittsfehler = "anmeldung.erforderlich";
    private const string WerKopf = "X-KanbanE-Wer";

    public static void Setze(IApplicationBuilder app, BL.Benutzer.Einrichtung einrichtung, Sitzung sitzung,
        Schluesselaufloesung keys, Handelndenaufloesung handelnde, Taktpruefung takt)
    {
        app.Use(async (kontext, weiter) =>
        {
            var liegtUnterApi = kontext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
            if (!liegtUnterApi)
            {
                await weiter(kontext);
                return;
            }

            kontext.Response.Headers.CacheControl = "no-store";
            var endpunkt = kontext.GetEndpoint();
            var hatAutorisierung = kontext.Request.Headers.TryGetValue("Authorization", out var autorisierung);
            var istAnonym = await IstAnonymAsync(Anonymitaet.Des(endpunkt), einrichtung, kontext.RequestAborted);
            var mussAnonymenWegMitKopfPruefen = hatAutorisierung && endpunkt?.Metadata.GetMetadata<PruefeAutorisierungAuchAnonym>() is not null;
            if (istAnonym && !mussAnonymenWegMitKopfPruefen)
            {
                await weiter(kontext);
                return;
            }

            var ausweis = await LoeseAusweisAufAsync(kontext, hatAutorisierung, autorisierung, sitzung, keys);
            if (ausweis.Benutzer is null)
            {
                await WeiseAbAsync(kontext, StatusCodes.Status401Unauthorized, Zutrittsfehler);
                return;
            }

            // Der Takt je Key kommt unmittelbar nach dem Ausweis und vor Wer-Kopf, Rechten und Körper (ADR-0115 Festlegung 3): die Abweisung verrät nichts und kostet fast nichts.
            if (takt.WeistAb(ausweis.Benutzer))
            {
                await WeiseAbWegenFlutAsync(kontext, keys, ausweis);
                return;
            }

            var zulassung = await PruefeZulassungAsync(kontext, ausweis.Benutzer, endpunkt, handelnde);
            await VermerkeNutzungAsync(kontext, keys, ausweis.Nutzung, zulassung);
            if (!zulassung.IstZugelassen)
            {
                await WeiseAbAsync(kontext, zulassung.Status, zulassung.Fehler!);
                return;
            }

            kontext.Items[Schluessel] = zulassung.Benutzer;
            await weiter(kontext);
        });
    }

    // Dieselbe Antwort für jeden Key (503, Retry-After fest 1, kein Zähler, keine Kennung); die Nutzung des Keys wird wie bei jeder Anfrage mit gültigem Key vermerkt (ADR-0063), die Person nicht.
    private static async Task WeiseAbWegenFlutAsync(HttpContext kontext, Schluesselaufloesung keys, Ausweis ausweis)
    {
        var abgewiesen = Zulassung.Abgewiesen(ausweis.Benutzer!, StatusCodes.Status503ServiceUnavailable, Flutgruende.ZuVieleAnfragen);
        await VermerkeNutzungAsync(kontext, keys, ausweis.Nutzung, abgewiesen);
        await Bremsantwort.Ueberlastet(kontext.Response, Flutgruende.ZuVieleAnfragen).ExecuteAsync(kontext);
    }

    // Feste Reihenfolge nach dem Ausweis: Key-Freigabe, Passwortpflicht, Kopf (ADR-0072). Der Kopf wird nur bei Zugang mit Key gelesen und nur,
    // wenn Freigabe und Passwortpflicht bestanden haben — ohne gültigen Ausweis erfährt niemand etwas über ihn; bei einer Sitzung nie.
    private static async Task<Zulassung> PruefeZulassungAsync(HttpContext kontext, AngemeldeterBenutzer benutzer, Endpoint? endpunkt,
        Handelndenaufloesung handelnde)
    {
        var abweisung = PruefeFreigabeUndPasswortpflicht(benutzer, endpunkt);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var kommtMitKey = benutzer.Zugang == Zugangsart.Key;
        if (!kommtMitKey)
        {
            return Zulassung.Zugelassen(benutzer);
        }

        var aufgeloest = await LoeseHandelndeAufAsync(kontext, benutzer, handelnde);
        return PruefeAgentensperre(aufgeloest, endpunkt);
    }

    // Die letzte Stufe vor dem Weg (ADR-0101 Festlegung 2): ein Agent ändert nie die Einstellungen eines Boards — nach dem Routing (die Herkunftsprüfung läuft davor), aber vor Handler, Körper und Board-Sicht, ohne Orakel.
    private static Zulassung PruefeAgentensperre(Zulassung aufgeloest, Endpoint? endpunkt)
    {
        if (!aufgeloest.IstZugelassen)
        {
            return aufgeloest;
        }

        var code = Agentensperre.Pruefe(aufgeloest.Benutzer, endpunkt?.Metadata.GetMetadata<Wegwirkung>());
        if (code is null)
        {
            return aufgeloest;
        }

        return Zulassung.Abgewiesen(aufgeloest.Benutzer, StatusCodes.Status403Forbidden, code);
    }

    private static Zulassung? PruefeFreigabeUndPasswortpflicht(AngemeldeterBenutzer benutzer, Endpoint? endpunkt)
    {
        var verlangtSitzung = benutzer.Zugang == Zugangsart.Key && !Keyfreigabe.GiltFuer(endpunkt);
        if (verlangtSitzung)
        {
            return Zulassung.Abgewiesen(benutzer, StatusCodes.Status403Forbidden, "anmeldung.sitzung-erforderlich");
        }

        var mussZuerstDasPasswortWechseln = benutzer.MussPasswortAendern && !Passwortpflicht.GiltFuer(endpunkt);
        if (mussZuerstDasPasswortWechseln)
        {
            return Zulassung.Abgewiesen(benutzer, StatusCodes.Status403Forbidden, Passwortpflicht.Fehlercode);
        }

        return null;
    }

    private static async Task<Zulassung> LoeseHandelndeAufAsync(HttpContext kontext, AngemeldeterBenutzer benutzer, Handelndenaufloesung handelnde)
    {
        var kopfwerte = Array.Empty<string>();
        var hatKopf = kontext.Request.Headers.TryGetValue(WerKopf, out var gesendet);
        if (hatKopf)
        {
            kopfwerte = gesendet.ToArray()!;
        }

        var ergebnis = await handelnde.AufloesenAsync(benutzer, kopfwerte, kontext.RequestAborted);
        if (ergebnis.IstAbgewiesen)
        {
            var status = StatusCodes.Status403Forbidden;
            var istFormfehler = ergebnis.Abweisungscode == Wercodes.Ungueltig;
            if (istFormfehler)
            {
                status = StatusCodes.Status400BadRequest;
            }

            return Zulassung.Abgewiesen(benutzer, status, ergebnis.Abweisungscode!);
        }

        var mitHandelnden = benutzer with { Handelnde = ergebnis.Handelnder };
        Anfragekontext.MerkeHandelnde(kontext, mitHandelnden.HandelndePersonId);
        return Zulassung.Zugelassen(mitHandelnden);
    }

    // Genau ein Vermerk je Aufruf mit gültigem Key, vor der Abweisung; die Person nur bei einem zugelassenen Aufruf (A00110, PO 7).
    private static async Task VermerkeNutzungAsync(HttpContext kontext, Schluesselaufloesung keys, Keynutzung? nutzung, Zulassung zulassung)
    {
        if (nutzung is null)
        {
            return;
        }

        int? person = null;
        if (zulassung.IstZugelassen)
        {
            person = zulassung.Benutzer.HandelndePersonId;
        }

        await keys.VermerkeNutzungAsync(nutzung, person, kontext.RequestAborted);
    }

    public static string Zugangstext(Zugangsart zugang) => zugang switch
    {
        Zugangsart.Sitzung => "sitzung",
        Zugangsart.Key => "key",
        _ => throw new ArgumentOutOfRangeException(nameof(zugang))
    };

    public static AngemeldeterBenutzer BenutzerAus(HttpContext kontext)
    {
        var istAngemeldet = kontext.Items.TryGetValue(Schluessel, out var benutzer) && benutzer is AngemeldeterBenutzer;
        if (!istAngemeldet)
        {
            throw new InvalidOperationException("Der Weg ist anonym gekennzeichnet und hat keinen angemeldeten Benutzer.");
        }

        return (AngemeldeterBenutzer)benutzer!;
    }

    private static async Task<bool> IstAnonymAsync(Anonymitaet anonymitaet, BL.Benutzer.Einrichtung einrichtung, CancellationToken ct)
    {
        var istImmerAnonym = anonymitaet == Anonymitaet.Immer;
        if (istImmerAnonym)
        {
            return true;
        }

        var istNurWaehrendDerEinrichtungAnonym = anonymitaet == Anonymitaet.WaehrendDerEinrichtung;
        if (!istNurWaehrendDerEinrichtungAnonym)
        {
            return false;
        }

        return await einrichtung.ZustandAsync(ct) == Einrichtungszustand.Offen;
    }

    private static async Task<AngemeldeterBenutzer?> LoeseSitzungAufAsync(HttpRequest anfrage, Sitzung sitzung, CancellationToken ct)
    {
        var wert = Sitzungscookie.Lies(anfrage);
        if (wert is null)
        {
            return null;
        }

        return await sitzung.AufloesenAsync(wert, ct);
    }

    private static async Task<Ausweis> LoeseAusweisAufAsync(HttpContext kontext, bool hatAutorisierung,
        StringValues autorisierung, Sitzung sitzung, Schluesselaufloesung keys)
    {
        if (hatAutorisierung)
        {
            return await LoeseKeyAufAsync(kontext, autorisierung, keys);
        }

        var benutzer = await LoeseSitzungAufAsync(kontext.Request, sitzung, kontext.RequestAborted);
        if (benutzer is not null)
        {
            Anfragekontext.MerkeZugang(kontext, Zugangstext(benutzer.Zugang), null);
        }

        return new Ausweis(benutzer, null);
    }

    private static async Task<Ausweis> LoeseKeyAufAsync(HttpContext kontext, StringValues autorisierung,
        Schluesselaufloesung keys)
    {
        var zugang = Zugangstext(Zugangsart.Key);
        Anfragekontext.MerkeZugang(kontext, zugang, null);
        var wert = Bearerkopf.SchluesselAus(autorisierung);
        if (wert is null)
        {
            Log.Information("key.abgewiesen grund={Grund} zugang={Zugang}", Schluesselaufloesung.FalscheForm, zugang);
            return new Ausweis(null, null);
        }

        var ergebnis = await keys.AufloesenAsync(wert, kontext.RequestAborted);
        var benutzer = ergebnis.Benutzer;
        if (benutzer is null)
        {
            Log.Information("key.abgewiesen grund={Grund} zugang={Zugang}", ergebnis.Abweisungsgrund, zugang);
            return new Ausweis(null, null);
        }

        Anfragekontext.MerkeZugang(kontext, zugang, benutzer.KeyId);
        Log.Information("key.ausgewiesen zugang={Zugang} keyId={KeyId}", zugang, benutzer.KeyId);
        return new Ausweis(benutzer, ergebnis.Nutzung);
    }

    // Jede 401 nennt das Schema (RFC 9110 11.6.1, RFC 6750 3) — immer genau denselben Wert, an diesem einen Ort. Abweichung von RFC 6750 3.1: weder `error`
    // noch `error_description`, auch nicht `invalid_token` für einen unbekannten Key; sonst unterschiede der Kopf „fehlt“ von „falsch“ und die 401 wäre ein
    // Orakel für Keys (Angriffsmatrix I0031 C2). Der RFC sagt hier nur SHOULD, und der Körper nennt den Grund ohnehin nie.
    private const string Herausforderung = "Bearer realm=\"kanbanE\"";

    private sealed record Ausweis(AngemeldeterBenutzer? Benutzer, Keynutzung? Nutzung);

    private sealed record Zulassung(AngemeldeterBenutzer Benutzer, int Status, string? Fehler)
    {
        public bool IstZugelassen => Fehler is null;

        public static Zulassung Zugelassen(AngemeldeterBenutzer benutzer) => new(benutzer, StatusCodes.Status200OK, null);

        public static Zulassung Abgewiesen(AngemeldeterBenutzer benutzer, int status, string fehler) => new(benutzer, status, fehler);
    }

    private static Task WeiseAbAsync(HttpContext kontext, int status, string fehler)
    {
        kontext.Response.StatusCode = status;
        var istUnbefugt = status == StatusCodes.Status401Unauthorized;
        if (istUnbefugt)
        {
            kontext.Response.Headers.WWWAuthenticate = Herausforderung;
        }

        return kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, fehler), kontext.RequestAborted);
    }
}
