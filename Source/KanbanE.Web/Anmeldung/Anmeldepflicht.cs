using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Benutzer.Keys;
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
        Schluesselaufloesung keys, Handelndenaufloesung handelnde)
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

            var benutzer = await LoeseAusweisAufAsync(kontext, hatAutorisierung, autorisierung, sitzung, keys);
            if (benutzer is null)
            {
                await WeiseAbAsync(kontext, StatusCodes.Status401Unauthorized, Zutrittsfehler);
                return;
            }

            var verlangtSitzung = benutzer.Zugang == Zugangsart.Key && !Keyfreigabe.GiltFuer(endpunkt);
            if (verlangtSitzung)
            {
                await WeiseAbAsync(kontext, StatusCodes.Status403Forbidden, "anmeldung.sitzung-erforderlich");
                return;
            }

            var mussZuerstDasPasswortWechseln = benutzer.MussPasswortAendern && !Passwortpflicht.GiltFuer(endpunkt);
            if (mussZuerstDasPasswortWechseln)
            {
                await WeiseAbAsync(kontext, StatusCodes.Status403Forbidden, Passwortpflicht.Fehlercode);
                return;
            }

            var mitHandelnden = await LoeseHandelndeAufAsync(kontext, benutzer, handelnde);
            if (mitHandelnden is null)
            {
                return;
            }

            kontext.Items[Schluessel] = mitHandelnden;
            await weiter(kontext);
        });
    }

    // Der Kopf wird nur bei Zugang mit Key gelesen, nach 401, Key-Freigabe und Passwortpflicht; bei einer Sitzung nie (ADR-0072 Festlegung 1).
    private static async Task<AngemeldeterBenutzer?> LoeseHandelndeAufAsync(HttpContext kontext, AngemeldeterBenutzer benutzer,
        Handelndenaufloesung handelnde)
    {
        var kommtMitKey = benutzer.Zugang == Zugangsart.Key;
        if (!kommtMitKey)
        {
            return benutzer;
        }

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

            await WeiseAbAsync(kontext, status, ergebnis.Abweisungscode!);
            return null;
        }

        var mitHandelnden = benutzer with { Handelnde = ergebnis.Handelnder };
        Anfragekontext.MerkeHandelnde(kontext, mitHandelnden.HandelndePersonId);
        return mitHandelnden;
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

    private static async Task<AngemeldeterBenutzer?> LoeseAusweisAufAsync(HttpContext kontext, bool hatAutorisierung,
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
        return benutzer;
    }

    private static async Task<AngemeldeterBenutzer?> LoeseKeyAufAsync(HttpContext kontext, StringValues autorisierung,
        Schluesselaufloesung keys)
    {
        var zugang = Zugangstext(Zugangsart.Key);
        Anfragekontext.MerkeZugang(kontext, zugang, null);
        var wert = Bearerkopf.SchluesselAus(autorisierung);
        if (wert is null)
        {
            Log.Information("key.abgewiesen grund={Grund} zugang={Zugang}", Schluesselaufloesung.FalscheForm, zugang);
            return null;
        }

        var ergebnis = await keys.AufloesenAsync(wert, kontext.RequestAborted);
        var benutzer = ergebnis.Benutzer;
        if (benutzer is null)
        {
            Log.Information("key.abgewiesen grund={Grund} zugang={Zugang}", ergebnis.Abweisungsgrund, zugang);
            return null;
        }

        Anfragekontext.MerkeZugang(kontext, zugang, benutzer.KeyId);
        Log.Information("key.ausgewiesen zugang={Zugang} keyId={KeyId}", zugang, benutzer.KeyId);
        return benutzer;
    }

    // Jede 401 nennt das Schema (RFC 9110 11.6.1, RFC 6750 3) — immer genau denselben Wert, an diesem einen Ort. Abweichung von RFC 6750 3.1: weder `error`
    // noch `error_description`, auch nicht `invalid_token` für einen unbekannten Key; sonst unterschiede der Kopf „fehlt“ von „falsch“ und die 401 wäre ein
    // Orakel für Keys (Angriffsmatrix I0031 C2). Der RFC sagt hier nur SHOULD, und der Körper nennt den Grund ohnehin nie.
    private const string Herausforderung = "Bearer realm=\"kanbanE\"";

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
