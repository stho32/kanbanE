using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Benutzer;

internal static class Benutzerendpunkt
{
    private const string Pfad = "/api/benutzer";
    private const string Abgewiesen = "benutzer.anlegen-abgewiesen grund={Grund}";

    public static void Bilde(IEndpointRouteBuilder app, BenutzerAnlegen benutzerAnlegen)
    {
        app.MapPost(Pfad, async (HttpContext kontext) =>
        {
            var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
            var darfBenutzerVerwalten = Instanzrecht.DarfBenutzerVerwalten(aufrufer);
            if (!darfBenutzerVerwalten)
            {
                return Beantworte(kontext, Anlegeergebnis.KeinRecht);
            }

            var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
            if (!istJson)
            {
                Log.Information(Abgewiesen, "kein-json");
                return Results.Json(Abweisung.Merke(kontext, "anfrage.kein-json"), statusCode: StatusCodes.Status415UnsupportedMediaType);
            }

            var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
            if (inhalt is null)
            {
                Log.Warning(Abgewiesen, "zu-gross");
                return Results.Json(Abweisung.Merke(kontext, "anfrage.zu-gross"), statusCode: StatusCodes.Status413PayloadTooLarge);
            }

            var rohangaben = LiesRohangaben(inhalt);
            if (rohangaben is null)
            {
                Log.Information(Abgewiesen, "ungueltig");
                return Results.BadRequest(Abweisung.Merke(kontext, "anfrage.ungueltig"));
            }

            var ergebnis = await benutzerAnlegen.AnlegenAsync(aufrufer, rohangaben, kontext.RequestAborted);
            return Beantworte(kontext, ergebnis);
        });
    }

    private static Benutzerrohangaben? LiesRohangaben(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var anmeldename = Jsonanfrage.Textfeld(dokument, "anmeldename");
        var kuerzel = Jsonanfrage.Textfeld(dokument, "kuerzel");
        var name = Jsonanfrage.Textfeld(dokument, "name");
        var passwort = Jsonanfrage.Textfeld(dokument, "passwort");
        if (anmeldename is null || kuerzel is null || name is null || passwort is null)
        {
            return null;
        }

        return new Benutzerrohangaben(anmeldename, kuerzel, name, passwort);
    }

    private static IResult Beantworte(HttpContext kontext, Anlegeergebnis ergebnis)
    {
        switch (ergebnis.Ausgang)
        {
            case Anlegeausgang.BenutzerAngelegt:
                var angaben = ergebnis.Angaben!;
                Log.Information("benutzer.angelegt kuerzel={Kuerzel}", angaben.Kuerzel);
                return Results.Json(new Benutzerantwort(angaben.Anmeldename, angaben.Kuerzel, angaben.Name, "human"), statusCode: StatusCodes.Status201Created);
            case Anlegeausgang.KeinRecht:
                Log.Information(Abgewiesen, "kein-recht");
                return Results.Json(Abweisung.Merke(kontext, ergebnis.Fehlercode!), statusCode: StatusCodes.Status403Forbidden);
            case Anlegeausgang.Ungueltig:
                Log.Information(Abgewiesen, "ungueltig");
                return Results.BadRequest(Abweisung.Merke(kontext, ergebnis.Fehlercode!));
            case Anlegeausgang.KuerzelVergeben:
                Log.Information(Abgewiesen, "kuerzel-vergeben");
                return Results.Conflict(Abweisung.Merke(kontext, ergebnis.Fehlercode!));
            case Anlegeausgang.AnmeldenameVergeben:
                Log.Information(Abgewiesen, "anmeldename-vergeben");
                return Results.Conflict(Abweisung.Merke(kontext, ergebnis.Fehlercode!));
            default:
                throw new InvalidOperationException($"Unbekannter Ausgang des Anlegens: {ergebnis.Ausgang}.");
        }
    }
}
