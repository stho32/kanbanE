using System.Text;
using KanbanE.BL.Zertifikate;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Zertifikate;

internal static class Stammzertifikatendpunkt
{
    internal const string Pfad = "/api/zertifikat";
    private const string PemMedientyp = "application/x-pem-file";
    private const string NichtVerfuegbar = "zertifikat.nicht-verfuegbar";

    internal static void Bilde(IEndpointRouteBuilder app, IZertifikatsablage ablage)
    {
        Func<HttpContext, IResult> abrufen = kontext => Abrufen(kontext, ablage);
        app.MapGet(Pfad, abrufen).Wirkung(Wirkungen.Anonym).Anonym()
            .Beschreibe("Liefert das Stammzertifikat der Instanz als PEM-Datei.")
            .Produces<string>(contentType: PemMedientyp)
            .Fehler(StatusCodes.Status404NotFound, NichtVerfuegbar);
    }

    private static IResult Abrufen(HttpContext kontext, IZertifikatsablage ablage)
    {
        var abruf = StammzertifikatBereitstellenInteractor.Lies(ablage);
        if (abruf.Zertifikat is { } zertifikat)
        {
            Log.Debug("zertifikat.heruntergeladen fingerabdruck={Fingerabdruck}", zertifikat.Fingerabdruck);
            kontext.Response.Headers.ContentDisposition = "attachment; filename=\"kanbanE-ca.pem\"";
            return Results.Bytes(Encoding.ASCII.GetBytes(zertifikat.Pem), PemMedientyp);
        }

        Log.Warning("zertifikat.nicht-verfuegbar grund={Grund}", abruf.Grund);
        return Results.NotFound(Abweisung.Merke(kontext, NichtVerfuegbar));
    }
}
