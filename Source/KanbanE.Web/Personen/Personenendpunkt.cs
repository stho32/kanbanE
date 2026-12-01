using System.Text.Json.Serialization;
using KanbanE.BL.Personen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Personen;

internal static class Personenendpunkt
{
    private const int AnzahlPflichtfelder = 3;

    public static void Bilde(IEndpointRouteBuilder app, PersonAnlegen personAnlegen)
    {
        Func<HttpContext, Task<IResult>> handler = kontext => LegePersonAnAsync(kontext, personAnlegen);
        app.MapPost("/api/personen", handler)
            .Beschreibe("Legt als angemeldeter Benutzer einen Agenten oder einen Menschen ohne Benutzerkonto an.")
            .BeschreibeKoerper<Personenkoerper>().Produces<Personenkoerper>(StatusCodes.Status201Created)
            .Fehler(StatusCodes.Status400BadRequest, "anfrage.ungueltig | kuerzel.ungueltig | name.ungueltig | art.ungueltig")
            .Fehler(StatusCodes.Status409Conflict, "person.kuerzel-vergeben | person.zu-viele")
            .Fehler(StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross")
            .Fehler(StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
    }

    private static async Task<IResult> LegePersonAnAsync(HttpContext kontext, PersonAnlegen personAnlegen)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json", "kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return WeiseAb(kontext, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross", "zu-gross");
        }

        var roh = LiesRohangaben(inhalt);
        if (roh is null)
        {
            return WeiseAb(kontext, StatusCodes.Status400BadRequest, "anfrage.ungueltig", "ungueltig");
        }

        var anlage = await personAnlegen.AnlegenAsync(aufrufer.Id, roh, kontext.RequestAborted);
        return Beantworte(kontext, anlage);
    }

    private static Personenrohangaben? LiesRohangaben(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var hatGenauDieAnzahlPflichtfelder = dokument.RootElement.EnumerateObject().Count() == AnzahlPflichtfelder;
        if (!hatGenauDieAnzahlPflichtfelder)
        {
            return null;
        }

        var kuerzel = Jsonanfrage.Textfeld(dokument, "kuerzel");
        var name = Jsonanfrage.Textfeld(dokument, "name");
        var art = Jsonanfrage.Textfeld(dokument, "art");
        return (kuerzel, name, art) switch
        {
            (string kuerzeltext, string namentext, string arttext) => new Personenrohangaben(kuerzeltext, namentext, arttext),
            _ => null
        };
    }

    private static IResult Beantworte(HttpContext kontext, Personenanlage anlage) => anlage switch
    {
        Personenanlage.PersonAngelegt angelegt => BestaetigeAnlage(angelegt.Angaben),
        Personenanlage.Ungueltig ungueltig => WeiseAb(kontext, StatusCodes.Status400BadRequest, ungueltig.Fehlercode, "ungueltig"),
        Personenanlage.KuerzelVergeben => WeiseAb(kontext, StatusCodes.Status409Conflict, "person.kuerzel-vergeben", "kuerzel-vergeben"),
        Personenanlage.ZuViele => WeiseAb(kontext, StatusCodes.Status409Conflict, "person.zu-viele", "zu-viele"),
        _ => throw new InvalidOperationException("Unbekannter Ausgang der Personenanlage.")
    };

    private static IResult BestaetigeAnlage(Personenangaben person)
    {
        var art = Personenangabenregel.ArtAlsText(person.Art);
        Log.Information("person.angelegt kuerzel={Kuerzel} art={Art}", person.Kuerzel, art);
        var antwort = new Personenkoerper(person.Kuerzel, person.Name, art);
        return Results.Json(antwort, statusCode: StatusCodes.Status201Created);
    }

    private static IResult WeiseAb(HttpContext kontext, int status, string fehlercode, string grund)
    {
        Log.Information("person.anlegen-abgewiesen grund={Grund}", grund);
        return Results.Json(Abweisung.Merke(kontext, fehlercode), statusCode: status);
    }

    private sealed record Personenkoerper(
        [property: JsonRequired] string Kuerzel, [property: JsonRequired] string Name, [property: JsonRequired] string Art);
}
