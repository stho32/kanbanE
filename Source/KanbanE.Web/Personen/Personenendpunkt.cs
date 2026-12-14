using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzerverwaltung.Anmeldungen;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.BL.Personen.Zustand;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Benutzerverwaltung;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Personen;

internal static class Personenendpunkt
{
    private const int AnzahlPflichtfelder = 3;
    private const string Pfad = "/api/personen";
    private const string Suchpfad = "/api/personen-suche";
    private const string Suchtextfehler = "lesen.suche-ungueltig";
    private const string OhneArtfilter = "-";

    public static void Bilde(IEndpointRouteBuilder app, PersonAnlegen personAnlegen, PersonenlisteLesen personenLesen, Personensuche personensuche)
    {
        Func<HttpContext, Task<IResult>> liesListe = kontext => LiesListeAsync(kontext, personenLesen);
        Func<HttpContext, Task<IResult>> suchePersonen = kontext => SucheAsync(kontext, personensuche);
        app.MapGet(Pfad, liesListe).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Liest als angemeldeter Benutzer eine Seite der Personen der Instanz, nach Name und Kürzel geordnet. Nur der Superadmin mit Sitzung (nie mit einem Key) bekommt je Person mit Benutzer zusätzlich das Feld „anmeldung“ (Anmeldename, Zustand, Anlegedatum, Superadmin-Merkmal; bei gelöschten Benutzern zusätzlich „verwaisteBoards“ mit Kurzname und Titel der Boards, die das Löschen verwaist hat und die noch keinen Administrator haben) und findet über den Suchtext auch den Anmeldenamen; für jeden anderen Zugang fehlt das Feld ganz.")
            .Abfrage("q", "Optionaler Suchtext, 0 bis 64 UTF-16-Einheiten nach dem Entfernen von Leerraum am Rand, ohne Steuerzeichen; trifft Name und Kürzel, beim Superadmin mit Sitzung auch den Anmeldenamen.")
            .Abfrage("art", "Optional „human“ oder „agent“; ohne Angabe beide Arten. Nicht zusammen mit „filter“.")
            .Abfrage("filter", "Optional " + string.Join(", ", Personenfiltercodes.Zerlegende.Select(code => $"„{code}“")) +
                " oder „alle“; die vier Filter zerlegen die Menge (jede Person steht in genau einem), ohne Angabe, leer oder „alle“ gilt alle. " +
                "Nicht zusammen mit „art“.")
            .Abfragezahl("seite", "Seitennummer 1 bis 2147483647 (Vorgabe 1).")
            .Abfragezahl("proSeite", "1 bis 100 Personen je Seite (Vorgabe 40).")
            .Produces<Personenlistemitanmeldungantwort>()
            .Fehler(StatusCodes.Status400BadRequest, "lesen.suche-ungueltig | lesen.art-ungueltig | lesen.filter-ungueltig | lesen.seite-ungueltig | lesen.pro-seite-ungueltig");
        app.MapGet(Suchpfad, suchePersonen).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Sucht Personen nach dem Anfang des Kürzels oder einem Teil des Namens; höchstens 20 Treffer.")
            .Abfrage("q", "Pflicht: Suchtext mit 1 bis 64 UTF-16-Einheiten nach dem Entfernen von Leerraum am Rand, ohne Steuerzeichen.")
            .Produces<Personensuchantwort>()
            .Fehler(StatusCodes.Status400BadRequest, Suchtextfehler);
        Func<HttpContext, Task<IResult>> handler = kontext => LegePersonAnAsync(kontext, personAnlegen);
        app.MapPost(Pfad, handler).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Legt als angemeldeter Benutzer einen Agenten oder einen Menschen ohne Benutzerkonto an. Mit einem Key nur Agenten: art „human“ ist mit Key 403 anmeldung.sitzung-erforderlich, nichts wird angelegt.")
            .BeschreibeKoerper<Personenkoerper>().Produces<Personenkoerper>(StatusCodes.Status201Created)
            .Fehler(StatusCodes.Status400BadRequest, "anfrage.ungueltig | kuerzel.ungueltig | name.ungueltig | art.ungueltig")
            .Fehler(StatusCodes.Status403Forbidden, "anmeldung.sitzung-erforderlich")
            .Fehler(StatusCodes.Status409Conflict, "person.kuerzel-vergeben | person.zu-viele")
            .Fehler(StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross")
            .Fehler(StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
    }

    private static async Task<IResult> LiesListeAsync(HttpContext kontext, PersonenlisteLesen personenLesen)
    {
        var abfrage = kontext.Request.Query;
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await personenLesen.AusfuehrenAsync(aufrufer, Abfragewert.Aus(abfrage["q"]), Abfragewert.Aus(abfrage["art"]),
            Abfragewert.Aus(abfrage["filter"]), Abfragewert.Aus(abfrage["seite"]), Abfragewert.Aus(abfrage["proSeite"]), kontext.RequestAborted);
        var zugang = Anmeldepflicht.Zugangstext(aufrufer.Zugang);
        return ergebnis switch
        {
            Personenlistenergebnis.Oeffentlich oeffentlich => AntworteMitListe(oeffentlich, zugang),
            Personenlistenergebnis.MitAnmeldungen mitAnmeldungen => AntworteMitListeUndAnmeldungen(mitAnmeldungen, zugang),
            Personenlistenergebnis.Abgewiesen abgewiesen => Results.BadRequest(Abweisung.Merke(kontext, FehlercodeAus(abgewiesen.Grund))),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens der Personen ist unbekannt.")
        };
    }

    private static string ZugangAus(HttpContext kontext) => Anmeldepflicht.Zugangstext(Anmeldepflicht.BenutzerAus(kontext).Zugang);

    private static IResult AntworteMitListe(Personenlistenergebnis.Oeffentlich gelesen, string zugang)
    {
        ProtokolliereLesen(gelesen.Seite, gelesen.Form, gelesen.Lesezaehlung, zugang);
        var eintraege = new List<Personenlistenantwort.Eintrag>(gelesen.Seite.Zeilenanzahl);
        foreach (var zeile in gelesen.Seite)
        {
            eintraege.Add(new Personenlistenantwort.Eintrag(zeile.Kuerzel, zeile.Name, Personenangabenregel.ArtAlsText(zeile.Art), zeile.MitBenutzer,
                Zustandsregel.AlsText(zeile.Zustand)));
        }

        return Results.Ok(new Personenlistenantwort(eintraege.AsReadOnly(), gelesen.Form.Seite, gelesen.Form.ProSeite, gelesen.Seite.Gesamt));
    }

    private static IResult AntworteMitListeUndAnmeldungen(Personenlistenergebnis.MitAnmeldungen gelesen, string zugang)
    {
        ProtokolliereLesen(gelesen.Seite, gelesen.Form, gelesen.Lesezaehlung, zugang);
        var eintraege = new List<Personenlistemitanmeldungantwort.Eintrag>(gelesen.Seite.Zeilenanzahl);
        var index = 0;
        foreach (var zeile in gelesen.Seite)
        {
            eintraege.Add(new Personenlistemitanmeldungantwort.Eintrag(zeile.Kuerzel, zeile.Name, Personenangabenregel.ArtAlsText(zeile.Art), zeile.MitBenutzer,
                Zustandsregel.AlsText(zeile.Zustand), AlsAntwort(gelesen.Anmeldungen[index])));
            index++;
        }

        return Results.Ok(new Personenlistemitanmeldungantwort(eintraege.AsReadOnly(), gelesen.Form.Seite, gelesen.Form.ProSeite, gelesen.Seite.Gesamt));
    }

    private static Personenlistemitanmeldungantwort.Anmeldungsantwort? AlsAntwort(Anmeldedaten? anmeldung)
    {
        if (anmeldung is null)
        {
            return null;
        }

        return new Personenlistemitanmeldungantwort.Anmeldungsantwort(anmeldung.Anmeldename, anmeldung.Zustand, anmeldung.AngelegtAm, anmeldung.IstSuperadmin,
            AlsAntwort(anmeldung.VerwaisteBoards));
    }

    // Nur Kurzname und Titel, nie die Kennung des Boards (Angriffsmatrix I0233 O16); ohne Angabe (nicht gelöscht) bleibt der Schlüssel fort.
    private static ReadOnlyCollection<Loeschantwort.VerwaistesBoard>? AlsAntwort(VerwaisteBoards? verwaiste)
    {
        if (verwaiste is null)
        {
            return null;
        }

        var boards = new List<Loeschantwort.VerwaistesBoard>(verwaiste.Anzahl);
        foreach (var board in verwaiste)
        {
            boards.Add(new Loeschantwort.VerwaistesBoard(board.Slug, board.Titel));
        }

        return boards.AsReadOnly();
    }

    // Nur Seite, Größe, Art, Filter und Zahlen — nie Suchtext, Name oder Anmeldename (Angriffsmatrix I0233 P1).
    private static void ProtokolliereLesen(Personenseite seite, Personenlistenform form, Lesezaehlung lesezaehlung, string zugang) =>
        Log.Information("personen.gelesen seite={Seite} proSeite={ProSeite} art={Art} filter={Filter} eintraege={Eintraege} abfragen={Abfragen} zeilen={Zeilen} zugang={Zugang}",
            form.Seite, form.ProSeite, ArtfilterAlsText(form.Art), FilterAlsText(form.Filter), seite.Zeilenanzahl, lesezaehlung.Abfragen, lesezaehlung.GelieferteZeilen, zugang);

    private static string ArtfilterAlsText(Personenart? art)
    {
        if (art is Personenart gewaehlt)
        {
            return Personenangabenregel.ArtAlsText(gewaehlt);
        }

        return OhneArtfilter;
    }

    private static string FilterAlsText(Personenfilter filter)
    {
        if (filter == Personenfilter.Alle)
        {
            return OhneArtfilter;
        }

        return Personenfiltercodes.Code(filter);
    }

    private static string FehlercodeAus(Personenlistenformgrund grund) => grund switch
    {
        Personenlistenformgrund.Suche => Suchtextfehler,
        Personenlistenformgrund.Art => "lesen.art-ungueltig",
        Personenlistenformgrund.Filter => "lesen.filter-ungueltig",
        Personenlistenformgrund.Seite => "lesen.seite-ungueltig",
        Personenlistenformgrund.ProSeite => "lesen.pro-seite-ungueltig",
        _ => throw new ArgumentOutOfRangeException(nameof(grund), grund, "Unbekannter Grund einer ungültigen Personenliste.")
    };

    private static async Task<IResult> SucheAsync(HttpContext kontext, Personensuche personensuche)
    {
        var ergebnis = await personensuche.SucheAsync(Abfragewert.Aus(kontext.Request.Query["q"]), kontext.RequestAborted);
        return ergebnis switch
        {
            Personensuchergebnis.Gesucht gesucht => AntworteMitTreffern(gesucht, ZugangAus(kontext)),
            Personensuchergebnis.Abgewiesen => Results.BadRequest(Abweisung.Merke(kontext, Suchtextfehler)),
            _ => throw new InvalidOperationException("Der Ausgang der Personensuche ist unbekannt.")
        };
    }

    private static IResult AntworteMitTreffern(Personensuchergebnis.Gesucht gesucht, string zugang)
    {
        var gefunden = gesucht.Treffer;
        Log.Information("personen.gesucht treffer={Treffer} mehr={Mehr} zeilen={Zeilen} zugang={Zugang}",
            gefunden.Trefferanzahl, gesucht.Mehr, gefunden.Lesezaehlung.GelieferteZeilen, zugang);
        var treffer = new List<Personensuchantwort.Suchtreffer>(gefunden.Trefferanzahl);
        foreach (var zeile in gefunden)
        {
            treffer.Add(new Personensuchantwort.Suchtreffer(zeile.Kuerzel, zeile.Name, Personenangabenregel.ArtAlsText(zeile.Art), zeile.MitBenutzer));
        }

        return Results.Ok(new Personensuchantwort(treffer.AsReadOnly(), gesucht.Mehr));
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

        // Menschen ohne Konto pflegt nur die Sitzung (R00103 K15): ein gestohlener Key führt keine menschlichen Identitäten in Historie und Zuständigkeit ein.
        var legtMenschenMitKeyAn = aufrufer.Zugang == Zugangsart.Key && Personenangabenregel.IstMensch(roh.Art);
        if (legtMenschenMitKeyAn)
        {
            return WeiseAb(kontext, StatusCodes.Status403Forbidden, "anmeldung.sitzung-erforderlich", "nur-mit-sitzung");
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
