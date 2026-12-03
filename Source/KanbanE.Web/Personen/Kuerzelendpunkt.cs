using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Personen;
using KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;
using KanbanE.BL.Personen.Kuerzelwechsel;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Personen;

// Nur mit Sitzung (kein .AuchMitKey(), keine Freigabe unter der Passwortpflicht): ein Key bekommt 403 vor dem Weg (Angriffsmatrix I0199 E1).
internal sealed class Kuerzelendpunkt(KuerzelAendern kuerzelAendern)
{
    public const string Folgenpfad = "/api/personen/{kuerzel}/kuerzel-folgen";
    public const string Wechselpfad = "/api/personen/{kuerzel}/kuerzel";
    private const string Abgewiesen = "person.kuerzel-abgewiesen grund={Grund}";
    private const string FeldNeu = "neu";
    private const string FeldBestaetigt = "bestaetigt";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, string, Task<IResult>> liesFolgen = LiesFolgenAsync;
        app.MapGet(Folgenpfad, liesFolgen)
            .Beschreibe("Zählt als Superadmin, was ein Wechsel des Kürzels berührt: Zuständigkeiten, die folgen, und Erwähnungen in Aufgaben und " +
                "Info-Bereichen aller Boards, die als Text stehen bleiben; nur Zahlen, ändert nichts.")
            .Abfrage(FeldNeu, "Pflicht: das neue Kürzel, 1 bis 8 Kleinbuchstaben oder Ziffern; ein früheres Kürzel ist vergeben.")
            .Produces<Kuerzelfolgenantwort>()
            .Fehler(400, "anfrage.ungueltig | kuerzel.ungueltig | kuerzel.unveraendert")
            .Fehler(403, "recht.fehlt | anmeldung.sitzung-erforderlich").Fehler(404, "person.unbekannt").Fehler(409, "person.kuerzel-vergeben");
        Func<HttpContext, string, Task<IResult>> wechsle = WechsleAsync;
        app.MapPut(Wechselpfad, wechsle)
            .Beschreibe("Ändert als Superadmin das Kürzel einer Person, nur mit bestaetigt: true; Zuständigkeiten, Rechte, Keys und Verlauf folgen, " +
                "das bisherige Kürzel wird nie wieder frei.")
            .BeschreibeKoerper<Kuerzelwechseleingabe>().Produces<Kuerzelwechselantwort>()
            .Fehler(400, "anfrage.ungueltig | kuerzel.ungueltig | kuerzel.unveraendert | kuerzel.unbestaetigt")
            .Fehler(403, "recht.fehlt | anmeldung.sitzung-erforderlich").Fehler(404, "person.unbekannt").Fehler(409, "person.kuerzel-vergeben")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private async Task<IResult> LiesFolgenAsync(HttpContext kontext, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var darfKuerzelAendern = Instanzrecht.DarfKuerzelAendern(aufrufer);
        if (!darfKuerzelAendern)
        {
            return Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht");
        }

        var neu = Lesewert.Aus(kontext.Request.Query[FeldNeu]);
        if (neu.Text is not string neuesKuerzel)
        {
            return Abweisen(kontext, StatusCodes.Status400BadRequest, "anfrage.ungueltig", "ungueltig");
        }

        var ergebnis = await kuerzelAendern.LiesFolgenAsync(aufrufer, kuerzel, neuesKuerzel, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    // Reihenfolge (Angriffsmatrix I0199 A5): Recht vor Inhaltstyp, Größe und Körper — wer nicht darf, erfährt nichts über Ziele.
    private async Task<IResult> WechsleAsync(HttpContext kontext, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var darfKuerzelAendern = Instanzrecht.DarfKuerzelAendern(aufrufer);
        if (!darfKuerzelAendern)
        {
            return Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht");
        }

        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json", "kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross", "zu-gross");
        }

        var eingabe = LiesEingabe(inhalt);
        if (eingabe is null)
        {
            return Abweisen(kontext, StatusCodes.Status400BadRequest, "anfrage.ungueltig", "ungueltig");
        }

        var ergebnis = await kuerzelAendern.AendereAsync(aufrufer, kuerzel, eingabe.Neu, eingabe.Bestaetigt, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    // Nur neu (Text, genau einmal) und bestaetigt; bestätigt ist allein der JSON-Wahrheitswert true (Angriffsmatrix I0199 N5, N7).
    private static Kuerzelwechseleingabe? LiesEingabe(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var felder = dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
        var kommtNeuGenauEinmal = felder.Count(name => name == FeldNeu) == 1;
        var hatNurBekannteFelderEinmal = felder.All(name => name is FeldNeu or FeldBestaetigt) && felder.Distinct().Count() == felder.Count;
        if (!kommtNeuGenauEinmal || !hatNurBekannteFelderEinmal)
        {
            return null;
        }

        var neu = Jsonanfrage.Textfeld(dokument, FeldNeu);
        if (neu is null)
        {
            return null;
        }

        var istBestaetigt = dokument.RootElement.TryGetProperty(FeldBestaetigt, out var bestaetigt) && bestaetigt.ValueKind == JsonValueKind.True;
        return new Kuerzelwechseleingabe(neu, istBestaetigt);
    }

    private static IResult Beantworte(HttpContext kontext, Kuerzelaenderung ergebnis) => ergebnis switch
    {
        Kuerzelaenderung.FolgenGezaehlt gezaehlt => Results.Ok(Kuerzelfolgenantwort.Aus(gezaehlt.Folgen)),
        Kuerzelaenderung.Gewechselt gewechselt => BestaetigeWechsel(gewechselt),
        Kuerzelaenderung.OhneKuerzelrecht => Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht"),
        Kuerzelaenderung.PersonUnbekannt => Abweisen(kontext, StatusCodes.Status404NotFound, "person.unbekannt", "unbekannt"),
        Kuerzelaenderung.NeuesUngueltig => Abweisen(kontext, StatusCodes.Status400BadRequest, "kuerzel.ungueltig", "ungueltig"),
        Kuerzelaenderung.NeuesGleichAltes => Abweisen(kontext, StatusCodes.Status400BadRequest, "kuerzel.unveraendert", "unveraendert"),
        Kuerzelaenderung.NeuesVergeben => Abweisen(kontext, StatusCodes.Status409Conflict, "person.kuerzel-vergeben", "vergeben"),
        Kuerzelaenderung.Unbestaetigt => Abweisen(kontext, StatusCodes.Status400BadRequest, "kuerzel.unbestaetigt", "unbestaetigt"),
        _ => throw new InvalidOperationException("Unbekannter Ausgang des Kürzelwechsels.")
    };

    private static IResult BestaetigeWechsel(Kuerzelaenderung.Gewechselt gewechselt)
    {
        Log.Information("person.kuerzel-geaendert personId={PersonId} benutzerId={BenutzerId}", gewechselt.PersonId, gewechselt.BenutzerId);
        return Results.Ok(new Kuerzelwechselantwort(gewechselt.Kuerzel, gewechselt.Name));
    }

    private static IResult Abweisen(HttpContext kontext, int status, string fehlercode, string grund)
    {
        Log.Information(Abgewiesen, grund);
        return Results.Json(Abweisung.Merke(kontext, fehlercode), statusCode: status);
    }

    private sealed record Kuerzelwechseleingabe([property: JsonRequired] string Neu, [property: JsonRequired] bool Bestaetigt);

    private sealed record Kuerzelwechselantwort(string Kuerzel, string Name);

    private sealed record Kuerzelfolgenantwort(int Zustaendigkeiten, int AufgabenMitErwaehnung, int InfobereicheMitErwaehnung, string Art, bool MitBenutzer)
    {
        public static Kuerzelfolgenantwort Aus(Kuerzelfolgen folgen) =>
            new(folgen.Zustaendigkeiten, folgen.AufgabenMitErwaehnung, folgen.InfobereicheMitErwaehnung, Personenangabenregel.ArtAlsText(folgen.Art),
                folgen.MitBenutzer);
    }
}
