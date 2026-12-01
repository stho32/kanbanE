using KanbanE.BL.Benutzerverwaltung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed class Benutzerverwaltungsendpunkt(BenutzerAuflisten auflisten, Benutzersuche suche)
{
    private const string Listenpfad = "/api/benutzer";
    private const string Suchpfad = "/api/benutzer-suche";
    private const string Abgewiesen = "benutzer.verwaltung-abgewiesen grund={Grund}";
    private const string Suchtextfehler = "lesen.suche-ungueltig";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, Task<IResult>> liesListe = LiesListeAsync;
        Func<HttpContext, Task<IResult>> sucheBenutzer = SucheAsync;
        app.MapGet(Listenpfad, liesListe).Beschreibe("Liest als Superadmin eine Seite der Benutzer der Instanz, nach Name und Kürzel geordnet.")
            .Abfrage("q", "Optionaler Suchtext, 0 bis 64 UTF-16-Einheiten nach dem Entfernen von Leerraum am Rand, ohne Steuerzeichen; trifft Name, Kürzel und Anmeldename.")
            .Abfragezahl("seite", "Seitennummer ab 1 (Vorgabe 1).")
            .Abfragezahl("proSeite", "1 bis 100 Benutzer je Seite (Vorgabe 40).")
            .Produces<Benutzerlistenantwort>()
            .Fehler(400, "lesen.seite-ungueltig | lesen.pro-seite-ungueltig | lesen.suche-ungueltig").Fehler(403, "recht.fehlt");
        app.MapGet(Suchpfad, sucheBenutzer).Beschreibe("Sucht Benutzer nach dem Anfang des Kürzels oder einem Teil des Namens; höchstens 20 Treffer.")
            .Abfrage("q", "Pflicht: Suchtext mit 1 bis 64 UTF-16-Einheiten nach dem Entfernen von Leerraum am Rand, ohne Steuerzeichen.")
            .Produces<Benutzersuchantwort>()
            .Fehler(400, Suchtextfehler)
            .AuchMitKey();
    }

    private async Task<IResult> LiesListeAsync(HttpContext kontext)
    {
        var abfrage = kontext.Request.Query;
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await auflisten.AuflistenAsync(aufrufer, Abfragewert.Aus(abfrage["q"]), Abfragewert.Aus(abfrage["seite"]),
            Abfragewert.Aus(abfrage["proSeite"]), kontext.RequestAborted);
        return ergebnis switch
        {
            Auflistungsergebnis.Aufgelistet aufgelistet => AntworteMitListe(aufgelistet),
            Auflistungsergebnis.OhneVerwaltungsrecht => LehneOhneRechtAb(kontext),
            Auflistungsergebnis.FormUngueltig ungueltig => LehneFormAb(kontext, FehlercodeAus(ungueltig.Grund)),
            _ => throw new InvalidOperationException("Der Ausgang des Auflistens der Benutzer ist unbekannt.")
        };
    }

    private static IResult AntworteMitListe(Auflistungsergebnis.Aufgelistet aufgelistet)
    {
        var liste = aufgelistet.Liste;
        Log.Information("benutzer.aufgelistet seite={Seite} proSeite={ProSeite} eintraege={Eintraege} abfragen={Abfragen} zeilen={Zeilen}",
            aufgelistet.Form.Seite, aufgelistet.Form.ProSeite, liste.Eintragsanzahl, liste.Lesemass.Abfragen, liste.Lesemass.GelieferteZeilen);
        var eintraege = new List<Benutzerlistenantwort.Eintrag>(liste.Eintragsanzahl);
        foreach (var eintrag in liste)
        {
            eintraege.Add(new Benutzerlistenantwort.Eintrag(eintrag.Kuerzel, eintrag.Name, eintrag.Anmeldename, eintrag.Zustand, eintrag.AngelegtAm));
        }

        return Results.Ok(new Benutzerlistenantwort(eintraege.AsReadOnly(), aufgelistet.Form.Seite, aufgelistet.Form.ProSeite, liste.Gesamt));
    }

    private async Task<IResult> SucheAsync(HttpContext kontext)
    {
        var ergebnis = await suche.SucheAsync(Abfragewert.Aus(kontext.Request.Query["q"]), kontext.RequestAborted);
        return ergebnis switch
        {
            Suchergebnis.MitTreffern mitTreffern => AntworteMitTreffern(mitTreffern),
            Suchergebnis.SuchtextUngueltig => LehneFormAb(kontext, Suchtextfehler),
            _ => throw new InvalidOperationException("Der Ausgang der Benutzersuche ist unbekannt.")
        };
    }

    private static IResult AntworteMitTreffern(Suchergebnis.MitTreffern mitTreffern)
    {
        var gefunden = mitTreffern.Treffer;
        Log.Information("benutzer.gesucht treffer={Treffer} mehr={Mehr} zeilen={Zeilen}",
            gefunden.Trefferanzahl, mitTreffern.Mehr, gefunden.Lesemass.GelieferteZeilen);
        var treffer = new List<Benutzersuchantwort.Suchtreffer>(gefunden.Trefferanzahl);
        foreach (var zeile in gefunden)
        {
            treffer.Add(new Benutzersuchantwort.Suchtreffer(zeile.Kuerzel, zeile.Name));
        }

        return Results.Ok(new Benutzersuchantwort(treffer.AsReadOnly(), mitTreffern.Mehr));
    }

    private static IResult LehneOhneRechtAb(HttpContext kontext)
    {
        Log.Information(Abgewiesen, "kein-recht");
        return Results.Json(Abweisung.Merke(kontext, "recht.fehlt"), statusCode: StatusCodes.Status403Forbidden);
    }

    private static IResult LehneFormAb(HttpContext kontext, string fehlercode)
    {
        Log.Information(Abgewiesen, "ungueltig");
        return Results.BadRequest(Abweisung.Merke(kontext, fehlercode));
    }

    private static string FehlercodeAus(Benutzerlistenformgrund grund)
    {
        return grund switch
        {
            Benutzerlistenformgrund.Seite => "lesen.seite-ungueltig",
            Benutzerlistenformgrund.ProSeite => "lesen.pro-seite-ungueltig",
            Benutzerlistenformgrund.Suche => Suchtextfehler,
            _ => throw new ArgumentOutOfRangeException(nameof(grund), grund, "Unbekannter Grund einer ungültigen Benutzerliste.")
        };
    }
}
