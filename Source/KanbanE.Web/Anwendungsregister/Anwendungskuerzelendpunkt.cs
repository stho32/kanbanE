using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Anwendungsregister;

internal sealed class Anwendungskuerzelendpunkt(AnwendungskuerzelAendern interactor)
{
    private const string Einzelpfad = "/api/anwendungen/{kuerzel}";
    private const string FeldNeu = Kuerzelwechseleingabe.FeldNeu;
    private const string Unbekannt = "anwendung.unbekannt";
    private const string Vergeben = "anwendung.kuerzel-vergeben";
    private const string KeinRecht = "recht.fehlt";
    private const string Eingabefehler = "anfrage.ungueltig | anwendung.kuerzel-ungueltig | kuerzel.unveraendert";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Einzelpfad + "/kuerzel-folgen", (Func<HttpContext, string, Task<IResult>>)LiesFolgenAsync)
            .Beschreibe("Zählt als Superadmin die betroffenen Herkünfte und Erwähnungen in allen Boards; ändert nichts.")
            .Abfrage(FeldNeu, "Pflicht: neues Kürzel mit 1 bis 8 Kleinbuchstaben oder Ziffern.")
            .Produces<Anwendungskuerzelfolgen>()
            .Fehler(400, Eingabefehler).Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich")
            .Fehler(404, Unbekannt).Fehler(409, Vergeben);
        app.MapPut(Einzelpfad + "/kuerzel", (Func<HttpContext, string, Task<IResult>>)WechsleAsync)
            .Beschreibe("Ändert als Superadmin das Kürzel einer Anwendung mit bestaetigt: true; das bisherige Kürzel wird nie wieder frei.")
            .BeschreibeKoerper<Kuerzelwechseleingabe>().Produces<Anwendung>()
            .Fehler(400, Eingabefehler + " | kuerzel.unbestaetigt").Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich")
            .Fehler(404, Unbekannt).Fehler(409, Vergeben).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private async Task<IResult> LiesFolgenAsync(HttpContext kontext, string kuerzel)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfKuerzelAendern = Instanzrecht.DarfKuerzelAendern(benutzer);
        if (!darfKuerzelAendern)
        {
            return Abweisen(kontext, 403, KeinRecht);
        }

        var neu = Lesewert.Aus(kontext.Request.Query[FeldNeu]);
        if (neu.Text is not string neuesKuerzel)
        {
            return Abweisen(kontext, 400, "anfrage.ungueltig");
        }

        var ergebnis = await interactor.LiesFolgenAsync(benutzer, kuerzel, neuesKuerzel, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    private async Task<IResult> WechsleAsync(HttpContext kontext, string kuerzel)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfKuerzelAendern = Instanzrecht.DarfKuerzelAendern(benutzer);
        if (!darfKuerzelAendern)
        {
            return Abweisen(kontext, 403, KeinRecht);
        }

        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, 415, "anfrage.kein-json");
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, 413, "anfrage.zu-gross");
        }

        var eingabe = Kuerzelwechseleingabe.Lies(inhalt);
        if (eingabe is null)
        {
            return Abweisen(kontext, 400, "anfrage.ungueltig");
        }

        var ergebnis = await interactor.AendereAsync(benutzer, kuerzel, eingabe.Neu, eingabe.Bestaetigt, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AnwendungskuerzelErgebnis ergebnis) => ergebnis switch
    {
        AnwendungskuerzelErgebnis.Gezaehlt gezaehlt => Results.Ok(gezaehlt.Folgen),
        AnwendungskuerzelErgebnis.Gewechselt gewechselt => Results.Ok(gewechselt.Anwendung),
        AnwendungskuerzelErgebnis.Abgewiesen abgewiesen => Abweisen(kontext, StatusFuer(abgewiesen.Fehler), abgewiesen.Fehler),
        _ => throw new InvalidOperationException("Unbekannter Ausgang des Anwendungskürzelwechsels.")
    };

    private static int StatusFuer(string fehler) => fehler switch
    {
        KeinRecht => 403,
        Unbekannt => 404,
        Vergeben => 409,
        "anwendung.kuerzel-ungueltig" or "kuerzel.unveraendert" or "kuerzel.unbestaetigt" => 400,
        _ => throw new ArgumentOutOfRangeException(nameof(fehler), fehler, "Kein HTTP-Status für diese Abweisung.")
    };

    private static IResult Abweisen(HttpContext kontext, int status, string fehler) =>
        Results.Json(Abweisung.Merke(kontext, fehler), statusCode: status);
}
