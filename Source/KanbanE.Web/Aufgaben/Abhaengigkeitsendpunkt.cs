using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00179, I0109): vier Wege mit Sitzung oder Key, ohne Körper. Die Tür entscheidet ohne Datenbank in der Reihenfolge 401 (Anmeldepflicht) → Form beider Kennungen (400 `aufgabe.ungueltig`)
// → Selbstbezug als geparste Kennung (400 `abhaengigkeit.selbst`, beide Arten) → Körper (413/400); beide Kennungen stammen aus den Werten derselben Route, die Kestrel genau einmal dekodiert hat — kein zweites
// Dekodieren. Jeder Fehler ist nur Status und Code, kein Satz (PO #109 (16)); die Sätze zeigt die Oberfläche. Das Protokoll nennt Kennungen, Art, Richtung, Ergebnis und die besuchte Zahl, nie Titel oder Nummer.
internal static class Abhaengigkeitsendpunkt
{
    public const string BrauchtPfad = "/api/aufgaben/{guid}/braucht/{vorgaenger}";
    public const string VerwandtPfad = "/api/aufgaben/{guid}/verwandt/{andere}";
    private const string Zeile = "aufgabe.abhaengigkeit aufgabeId={AufgabeId} gegenstueckId={GegenstueckId} art={Art} richtung={Richtung} ergebnis={Ergebnis} besucht={Besucht}";

    public static void Bilde(IEndpointRouteBuilder app, AbhaengigkeitAendern aendern)
    {
        Beschreibe(app.MapPut(BrauchtPfad, (HttpContext kontext, string guid, string vorgaenger) => AendereAsync(kontext, guid, vorgaenger, aendern, Abhaengigkeitsart.Braucht, Abhaengigkeitsrichtung.Setzen))
            .Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(), "Hält fest, dass die Aufgabe im Pfad eine andere braucht (Depends On): sie wartet auf sie, solange diese offen ist. Weist einen Kreis ab "
            + "(abhaengigkeit.kreis, auch über Aufgaben, die der Aufrufer nicht sieht) und mehr als 20 Vorgänger oder 200 Nachfolger; wiederholbar, eine Wiederholung ändert nichts. Antwort ist die Leseantwort der Aufgabe im Pfad.");
        Beschreibe(app.MapDelete(BrauchtPfad, (HttpContext kontext, string guid, string vorgaenger) => AendereAsync(kontext, guid, vorgaenger, aendern, Abhaengigkeitsart.Braucht, Abhaengigkeitsrichtung.Entfernen))
            .Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(), "Nimmt zurück, dass die Aufgabe im Pfad eine andere braucht; auch eine nicht bestehende Kante, wiederholbar. Antwort ist die Leseantwort der Aufgabe im Pfad.");
        Beschreibe(app.MapPut(VerwandtPfad, (HttpContext kontext, string guid, string andere) => AendereAsync(kontext, guid, andere, aendern, Abhaengigkeitsart.Verwandt, Abhaengigkeitsrichtung.Setzen))
            .Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(), "Verknüpft die Aufgabe im Pfad mit einer anderen als verwandt (Relates To), ohne Wirkung auf das Warten; die Kante gilt von beiden Seiten, höchstens 50 je Aufgabe; "
            + "wiederholbar. Antwort ist die Leseantwort der Aufgabe im Pfad.");
        Beschreibe(app.MapDelete(VerwandtPfad, (HttpContext kontext, string guid, string andere) => AendereAsync(kontext, guid, andere, aendern, Abhaengigkeitsart.Verwandt, Abhaengigkeitsrichtung.Entfernen))
            .Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(), "Löst die Verwandtschaft der Aufgabe im Pfad mit einer anderen; auch eine nicht bestehende, wiederholbar. Antwort ist die Leseantwort der Aufgabe im Pfad.");
    }

    private static void Beschreibe(RouteHandlerBuilder weg, string text) =>
        weg.Beschreibe(text).Produces<Aufgabenleseantwort>()
            .Fehler(400, "aufgabe.ungueltig | abhaengigkeit.selbst | anfrage.ungueltig")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden")
            .Fehler(408, "anfrage.zu-langsam").Fehler(409, "abhaengigkeit.kreis | abhaengigkeit.zu-verzweigt | abhaengigkeit.zu-viele | abhaengigkeit.ziel-voll")
            .Fehler(413, "anfrage.zu-gross").Fehler(503, "abhaengigkeit.beschaeftigt");

    private static async Task<IResult> AendereAsync(HttpContext kontext, string guid, string gegenstueck, AbhaengigkeitAendern aendern, Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung)
    {
        var wartend = Aufgabenkennung.Aus(guid);
        var gegen = Aufgabenkennung.Aus(gegenstueck);
        if (wartend is null || gegen is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        if (Selbstbezug.Ist(wartend, gegen))
        {
            return WeiseAb(kontext, 400, "abhaengigkeit.selbst");
        }

        var koerperfehler = await Leerkoerper.PruefeAsync(kontext);
        if (koerperfehler is not null)
        {
            return WeiseAb(kontext, koerperfehler.Status, koerperfehler.Grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, art, richtung, wartend, gegen, kontext.RequestAborted);
        return Beantworte(kontext, wartend, gegen, art, richtung, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, Aufgabenkennung wartend, Aufgabenkennung gegen, Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung, Abhaengigkeitsergebnis ergebnis)
    {
        var (status, grund, besucht) = ergebnis switch
        {
            Abhaengigkeitsergebnis.Gesetzt gesetzt => (200, null, gesetzt.Besucht),
            Abhaengigkeitsergebnis.Entfernt => (200, null, 0),
            Abhaengigkeitsergebnis.Unveraendert => (200, null, 0),
            Abhaengigkeitsergebnis.NichtGefunden => (404, "aufgabe.nicht-gefunden", 0),
            Abhaengigkeitsergebnis.OhneBearbeitungsrecht => (403, "recht.fehlt", 0),
            Abhaengigkeitsergebnis.SelbstVerweis => (400, "abhaengigkeit.selbst", 0),
            Abhaengigkeitsergebnis.Kreis kreis => (409, "abhaengigkeit.kreis", kreis.Besucht),
            Abhaengigkeitsergebnis.ZuVerzweigt verzweigt => (409, "abhaengigkeit.zu-verzweigt", verzweigt.Besucht),
            Abhaengigkeitsergebnis.ZuViele => (409, "abhaengigkeit.zu-viele", 0),
            Abhaengigkeitsergebnis.ZielVoll => (409, "abhaengigkeit.ziel-voll", 0),
            Abhaengigkeitsergebnis.Beschaeftigt => (503, "abhaengigkeit.beschaeftigt", 0),
            _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern einer Abhängigkeit.")
        };
        var kennungen = KennungenFuerDasProtokoll(wartend, gegen, ergebnis);
        Log.Information(Zeile, kennungen.Aufgabe, kennungen.Gegenstueck, art == Abhaengigkeitsart.Braucht ? "braucht" : "verwandt",
            richtung == Abhaengigkeitsrichtung.Setzen ? "setzen" : "entfernen", ErgebnisText(ergebnis), besucht);
        if (grund is not null)
        {
            if (ergebnis is Abhaengigkeitsergebnis.Beschaeftigt)
            {
                kontext.Response.Headers.RetryAfter = "1";
            }

            return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
        }

        return Results.Ok(Aufgabenleseantwort.Aus(Bild(ergebnis)));
    }

    // Die Kennung der Aufgabe im Pfad steht nur in der Zeile, wenn der Aufrufer sie sehen darf (wie bei den Signalen): nach 404 und 403 fehlen beide.
    private static (string Aufgabe, string Gegenstueck) KennungenFuerDasProtokoll(Aufgabenkennung wartend, Aufgabenkennung gegen, Abhaengigkeitsergebnis ergebnis) => ergebnis switch
    {
        Abhaengigkeitsergebnis.NichtGefunden => ("-", "-"),
        Abhaengigkeitsergebnis.OhneBearbeitungsrecht => (wartend.Text, "-"),
        _ => (wartend.Text, gegen.Text)
    };

    private static string ErgebnisText(Abhaengigkeitsergebnis ergebnis) => ergebnis switch
    {
        Abhaengigkeitsergebnis.Gesetzt => "gesetzt",
        Abhaengigkeitsergebnis.Entfernt => "entfernt",
        Abhaengigkeitsergebnis.Unveraendert => "unveraendert",
        Abhaengigkeitsergebnis.NichtGefunden => "nicht-gefunden",
        Abhaengigkeitsergebnis.OhneBearbeitungsrecht => "recht-fehlt",
        Abhaengigkeitsergebnis.SelbstVerweis => "selbst",
        Abhaengigkeitsergebnis.Kreis => "kreis",
        Abhaengigkeitsergebnis.ZuVerzweigt => "zu-verzweigt",
        Abhaengigkeitsergebnis.ZuViele => "zu-viele",
        Abhaengigkeitsergebnis.ZielVoll => "ziel-voll",
        Abhaengigkeitsergebnis.Beschaeftigt => "beschaeftigt",
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern einer Abhängigkeit.")
    };

    private static Aufgabenbild Bild(Abhaengigkeitsergebnis ergebnis) => ergebnis switch
    {
        Abhaengigkeitsergebnis.Gesetzt gesetzt => gesetzt.Aufgabe,
        Abhaengigkeitsergebnis.Entfernt entfernt => entfernt.Aufgabe,
        Abhaengigkeitsergebnis.Unveraendert unveraendert => unveraendert.Aufgabe,
        _ => throw new InvalidOperationException("Dieser Ausgang trägt keine Aufgabe.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund)
    {
        Log.Information("aufgabe.abgewiesen grund={Grund}", grund);
        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }
}
