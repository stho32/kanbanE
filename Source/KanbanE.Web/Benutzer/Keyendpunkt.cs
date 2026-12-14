using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Personen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Benutzer;

internal static class Keyendpunkt
{
    private const string Pfad = "/api/wer/keys";
    private const string Einzelpfad = "/api/wer/keys/{id}";

    public static void Bilde(IEndpointRouteBuilder app, ApiKeyAnlegen interactor, ApiKeyWiderrufen widerrufen)
    {
        Func<HttpContext, Task<IResult>> anlegen = kontext => AnlegenAsync(kontext, interactor);
        Func<HttpContext, Task<IResult>> lesen = kontext => LesenAsync(kontext, interactor);
        app.MapPost(Pfad, anlegen).Wirkung(Wirkungen.Eigen).Beschreibe("Legt einen eigenen API-Key an und gibt seinen Schlüssel einmal aus.")
            .BeschreibeKoerper<Keyeingabe>().Produces<Keyausgabe>(201)
            .Fehler(400, "anfrage.ungueltig | name.ungueltig").Fehler(403, "anmeldung.sitzung-erforderlich")
            .Fehler(409, "key.name-vergeben | key.zu-viele").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapGet(Pfad, lesen).Wirkung(Wirkungen.Eigen).Beschreibe("Listet die eigenen API-Keys ohne Schlüssel, mit letzter Nutzungsminute und handelnder Person (beide null, wenn nie erfasst).")
            .Produces<KeylistenAntwort>().Fehler(403, "anmeldung.sitzung-erforderlich");
        app.MapDelete(Einzelpfad, (HttpContext kontext, string id) => WiderrufenAsync(kontext, widerrufen, id)).Wirkung(Wirkungen.Eigen)
            .Beschreibe("Widerruft einen eigenen API-Key endgültig; die Zeile bleibt mit ihrem Zeitpunkt in der Liste, ein zweiter Widerruf ändert nichts.")
            .Produces(204).Fehler(403, "anmeldung.sitzung-erforderlich").Fehler(404, "key.unbekannt");
    }

    private static async Task<IResult> WiderrufenAsync(HttpContext kontext, ApiKeyWiderrufen interactor, string id)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var ausgang = await interactor.AusfuehrenAsync(aufrufer, id, kontext.RequestAborted);
        return ausgang switch
        {
            Keywiderrufausgang.Widerrufen => Results.NoContent(),
            Keywiderrufausgang.Unbekannt => Fehler(kontext, StatusCodes.Status404NotFound, "key.unbekannt"),
            _ => throw new InvalidOperationException("Inkonsistentes Ergebnis des Key-Widerrufs.")
        };
    }

    private static async Task<IResult> AnlegenAsync(HttpContext kontext, ApiKeyAnlegen interactor)
    {
        var hatJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!hatJson)
        {
            return Fehler(kontext, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Fehler(kontext, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        var name = LiesName(inhalt);
        if (name is null)
        {
            return Fehler(kontext, StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await interactor.AnlegenAsync(aufrufer, name, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    private static async Task<IResult> LesenAsync(HttpContext kontext, ApiKeyAnlegen interactor)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var eigene = await interactor.LiesEigeneAsync(aufrufer, kontext.RequestAborted);
        var antwort = new List<KeylistenEintrag>(eigene.Anzahl);
        foreach (var key in eigene)
        {
            antwort.Add(AlsListeneintrag(key));
        }
        return Results.Ok(new KeylistenAntwort(antwort.AsReadOnly()));
    }

    private static KeylistenEintrag AlsListeneintrag(Keyeintrag key)
    {
        KeypersonAntwort? zuletztAls = null;
        if (key.ZuletztAls is { } person)
        {
            zuletztAls = new KeypersonAntwort(person.Kuerzel, Personenangabenregel.ArtAlsText(person.Art));
        }

        return new KeylistenEintrag(key.Id, key.Name, key.AngelegtAm, key.WiderrufenAm, key.ZuletztBenutztAm, zuletztAls);
    }

    private static string? LiesName(byte[] inhalt)
    {
        using var objekt = Jsonanfrage.LiesObjekt(inhalt);
        if (objekt is null)
        {
            return null;
        }

        var namen = 0;
        foreach (var feld in objekt.RootElement.EnumerateObject())
        {
            if (feld.NameEquals("name"))
            {
                namen++;
                continue;
            }

            var istServerangabe = feld.Name is "schluessel" or "benutzerId" or "id" or "angelegtAm";
            if (!istServerangabe)
            {
                return null;
            }
        }

        if (namen != 1)
        {
            return null;
        }
        return Jsonanfrage.Textfeld(objekt, "name");
    }

    private static IResult Beantworte(HttpContext kontext, Keyanlageergebnis ergebnis) => ergebnis.Ausgang switch
    {
        Keyanlegeausgang.Angelegt when ergebnis.Eintrag is { } eintrag && ergebnis.Schluessel is { } schluessel =>
            Results.Json(new Keyausgabe(eintrag.Id, eintrag.Name, schluessel, eintrag.AngelegtAm),
                statusCode: StatusCodes.Status201Created),
        Keyanlegeausgang.Ungueltig => Fehler(kontext, StatusCodes.Status400BadRequest, "name.ungueltig"),
        Keyanlegeausgang.NameVergeben => Fehler(kontext, StatusCodes.Status409Conflict, "key.name-vergeben"),
        Keyanlegeausgang.ZuViele => Fehler(kontext, StatusCodes.Status409Conflict, "key.zu-viele"),
        Keyanlegeausgang.OhneZugang => Fehler(kontext, StatusCodes.Status401Unauthorized, "anmeldung.erforderlich"),
        _ => throw new InvalidOperationException("Inkonsistentes Ergebnis der API-Key-Anlage.")
    };

    private static IResult Fehler(HttpContext kontext, int status, string code) =>
        Results.Json(Abweisung.Merke(kontext, code), statusCode: status);

    private sealed record Keyeingabe([property: JsonRequired] string Name);

    private sealed record Keyausgabe(Guid Id, string Name, string Schluessel, DateTimeOffset AngelegtAm)
    {
        public override string ToString() => nameof(Keyausgabe);
    }

    private sealed record KeylistenAntwort(IReadOnlyList<KeylistenEintrag> Keys);

    private sealed record KeylistenEintrag(Guid Id, string Name, DateTimeOffset AngelegtAm,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? WiderrufenAm,
        DateTimeOffset? ZuletztBenutztAm, KeypersonAntwort? ZuletztAls);

    private sealed record KeypersonAntwort(string Kuerzel, string Art);
}
