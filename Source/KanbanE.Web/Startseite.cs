using KanbanE.BL.Wege;
using KanbanE.Web.Api;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using KanbanE.Web.Protokoll;
using Microsoft.Extensions.FileProviders;

namespace KanbanE.Web;

/// <summary>
/// Liefert index.html mit einer Versionsangabe an jedem eigenen Skript und Stil. Der Browser hält die Dateien eine Stunde frisch;
/// ohne die Angabe träfe nach einem Update eine alte Datei unter derselben Adresse auf die neue Startseite.
/// </summary>
internal sealed partial class Startseite
{
    public const string Dateiname = "index.html";

    private readonly byte[] _inhalt;

    private Startseite(byte[] inhalt)
    {
        _inhalt = inhalt;
    }

    public static Startseite Lade(IFileProvider dateien)
    {
        var html = LiesText(dateien, Dateiname);
        var mitVersion = EigeneDateien().Replace(html, treffer =>
        {
            var pfad = treffer.Groups["pfad"].Value;
            return $"{treffer.Groups["art"].Value}=\"{pfad}?v={Fingerabdruck(dateien, pfad)}\"";
        });
        return new Startseite(Encoding.UTF8.GetBytes(mitVersion));
    }

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, Task> beantworte = Beantworte;
        app.MapGet("/" + Dateiname, beantworte).Wirkung(Wirkungen.Anonym);

        // Das Muster des Rückfalls ohne Angabe überspringt Adressen mit Dateiendung. Dieser zweite Rückfall beantwortet auch
        // eine Adresse auf ".js" ohne Datei mit der Startseite (200 statt 404); die Auslieferungsprüfung nutzt das als
        // Positivkontrolle. Andere Endungen ohne Datei bleiben bei 404.
        app.MapFallback(@"/{**skript:regex(\.js$)}", beantworte).OhneWirkung(Wirkungsausnahme.Startseite);
        app.MapFallback(beantworte).OhneWirkung(Wirkungsausnahme.Startseite);
    }

    private async Task Beantworte(HttpContext kontext)
    {
        var istAbruf = HttpMethods.IsGet(kontext.Request.Method) || HttpMethods.IsHead(kontext.Request.Method);
        if (!istAbruf)
        {
            kontext.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        // „//api/personen“ liegt für die Anmeldepflicht nicht unter /api: ein solcher Pfad bekommt nie die Startseite mit 200.
        var siehtAusWieEinApiWeg = IstApiPfadMitLeerenSegmenten(kontext.Request.Path.Value);
        if (siehtAusWieEinApiWeg)
        {
            kontext.Response.StatusCode = StatusCodes.Status404NotFound;
            await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, "weg.unbekannt"), kontext.RequestAborted);
            return;
        }

        kontext.Response.ContentType = "text/html; charset=utf-8";
        kontext.Response.Headers.CacheControl = "no-cache";
        kontext.Response.ContentLength = _inhalt.Length;
        await kontext.Response.Body.WriteAsync(_inhalt, kontext.RequestAborted);
    }

    private static bool IstApiPfadMitLeerenSegmenten(string? pfad)
    {
        if (pfad is null)
        {
            return false;
        }

        var ohneFuehrendeSchraegstriche = pfad.TrimStart('/');
        var istApiWurzel = string.Equals(ohneFuehrendeSchraegstriche, "api", StringComparison.OrdinalIgnoreCase);
        return istApiWurzel || ohneFuehrendeSchraegstriche.StartsWith("api/", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex("(?<art>src|href)=\"(?<pfad>/[A-Za-z0-9_.-]+\\.(?:js|css))\"")]
    private static partial Regex EigeneDateien();

    private static string Fingerabdruck(IFileProvider dateien, string pfad)
    {
        using var datei = dateien.GetFileInfo(pfad).CreateReadStream();
        var hash = SHA256.HashData(datei);
        return Convert.ToHexStringLower(hash)[..12];
    }

    private static string LiesText(IFileProvider dateien, string pfad)
    {
        using var leser = new StreamReader(dateien.GetFileInfo(pfad).CreateReadStream(), Encoding.UTF8);
        return leser.ReadToEnd();
    }
}
