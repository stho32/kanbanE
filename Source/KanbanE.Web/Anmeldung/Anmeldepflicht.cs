using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.Web.Protokoll;
using Microsoft.Extensions.Primitives;
using Serilog;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldepflicht
{
    private const string Schluessel = "kanbanE.angemeldeter-benutzer";
    private const string Zutrittsfehler = "anmeldung.erforderlich";

    public static void Setze(IApplicationBuilder app, BL.Benutzer.Einrichtung einrichtung, Sitzung sitzung,
        Schluesselaufloesung keys)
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

            kontext.Items[Schluessel] = benutzer;
            await weiter(kontext);
        });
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
        var wert = LiesBearer(autorisierung);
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

    private static string? LiesBearer(StringValues werte)
    {
        const string schema = "Bearer ";
        var hatEinzelnenBearerwert = werte.Count == 1 && werte[0]?.StartsWith(schema, StringComparison.OrdinalIgnoreCase) == true;
        if (!hatEinzelnenBearerwert)
        {
            return null;
        }
        return werte[0]![schema.Length..];
    }

    private static Task WeiseAbAsync(HttpContext kontext, int status, string fehler)
    {
        kontext.Response.StatusCode = status;
        return kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, fehler), kontext.RequestAborted);
    }
}
