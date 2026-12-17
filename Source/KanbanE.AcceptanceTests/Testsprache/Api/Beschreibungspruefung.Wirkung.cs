using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// I0089 F0101 B1360 (ADR-0088, PO #287 (3)) und I0090 F0103 B1368 (ADR-0089): Wirkung, Mindeststufe und Nachtragsstufe stehen, wo sie belegt sind,
// gleich in Kurzform, Vollform, Einzelheiten je Weg und Seite; jeder Weg, auch jeder lesende, trägt seine Wirkung, ein lesender Weg nie eine Nachtragsstufe.
internal sealed partial class Beschreibungspruefung
{
    private static readonly ImmutableArray<string> Wirkungsfeldnamen = ["wirkung", "mindeststufe", "nachtragsstufe"];
    private static readonly ImmutableArray<string> Lesemethoden = ["GET", "HEAD", "OPTIONS"];

    // Die lesenden Wege, die mehr als „eingeladen“ verlangen (A00144, I0090): nur die Rechteliste und die Löschfolgen eines Boards, beide für Administratoren.
    // Jeder andere lesende Weg trägt genau „eingeladen“ oder keine Stufe (Wirkung ohne Board).
    public static readonly IReadOnlyList<string> LesewegeFuerAdministratoren = ["/api/boards/{slug}/rechte", "/api/boards/{slug}/loeschfolgen"];

    // Die feste Liste der Wege ohne Boardbezug (A00143): jede Änderung ist ein sichtbarer Diff dieser Zeilen, jeder Eintrag trägt seinen Grund.
    public static readonly IReadOnlyDictionary<string, (string Wirkung, string Grund)> FesteListe = new Dictionary<string, (string, string)>
    {
        ["POST /api/boards/{slug}/benutzt"] = ("eigen", "schreibt nur die eigene Nutzungsmarke, keinen Boardinhalt"),
        ["PATCH /api/wer/vorlieben"] = ("eigen", "eigene Anzeigeeinstellungen"),
        ["POST /api/wer/keys"] = ("eigen", "eigene Keys, nur Sitzung"),
        ["DELETE /api/wer/keys/{id}"] = ("eigen", "eigene Keys, nur Sitzung"),
        ["PUT /api/wer/passwort"] = ("eigen", "eigenes Passwort, auch bei Passwortpflicht"),
        ["POST /api/boards"] = ("offen", "legt ein eigenes Board an, der Anleger wird Administrator"),
        ["POST /api/aufgaben/ohne-board"] = ("offen", "Aufgabe ohne Board: ohne Board gibt es kein Boardrecht zu prüfen, die Aufgabe gehört ihrem Anleger (R00154, PO #98 Frage 1)"),
        ["POST /api/personen"] = ("offen", "Instanz-Person, kein Boardweg (PO #89 Frage 1)"),
        ["PUT /api/personen/{kuerzel}/zustand"] = ("offen", "Instanz-Person, kein Boardweg (PO #89 Frage 1)"),
        ["POST /api/sitzung"] = ("anonym", "Anmelden"),
        ["DELETE /api/sitzung"] = ("anonym", "Abmelden, idempotent"),
        ["POST /api/einrichtung/superadmin"] = ("anonym", "nur vor der Einrichtung anonym"),
        ["GET /api/benutzer-suche"] = ("offen", "Verzeichnis der Instanz, jeder Angemeldete (R00054), keine Boards je Person"),
        ["GET /api/personen"] = ("offen", "Verzeichnis der Instanz, jeder Angemeldete (R00054), keine Boards je Person"),
        ["GET /api/personen-suche"] = ("offen", "Verzeichnis der Instanz, jeder Angemeldete (R00054), keine Boards je Person"),
        ["GET /api/signale"] = ("offen", "Vorgabe der Instanz, ohne Bezug zu einem Board"),
        ["GET /api/klassen"] = ("offen", "Klassen-Vorgabe der Instanz, ohne Bezug zu einem Board"),
        ["GET /api/anwendungen"] = ("offen", "Verzeichnis der Instanz, ohne Bezug zu einem Board"),
        ["GET /api/anwendungen/{kuerzel}"] = ("offen", "Eintrag des Verzeichnisses der Instanz, ohne Bezug zu einem Board"),
        ["GET /api/git-remotes"] = ("offen", "Verzeichnis der Instanz, ohne Bezug zu einem Board"),
        ["GET /api/transkripte/vorgabe"] = ("offen", "Vorgabe der Instanz, ohne Bezug zu einem Board"),
        ["GET /api/wer"] = ("eigen", "nur der eigene Zugang"),
        ["GET /api/wer/keys"] = ("eigen", "nur die eigenen Keys"),
        ["GET /api/instanz"] = ("anonym", "Adresse und Version der Instanz"),
        ["GET /api/zertifikat"] = ("anonym", "Stammzertifikat zum Einrichten der Vertrauensstellung"),
        ["GET /api/openapi.json"] = ("anonym", "statische API-Beschreibung"),
        ["GET /api/endpunkte"] = ("anonym", "statische API-Beschreibung"),
        ["GET /api"] = ("anonym", "statische API-Beschreibung als Seite")
    };

    public static void PruefeWirkungsfelder(JsonElement eintrag, JsonElement dokumentoperation, string weg)
    {
        foreach (var feld in Wirkungsfeldnamen)
        {
            var imDokument = dokumentoperation.TryGetProperty("x-" + feld, out var erwartet);
            var istDa = eintrag.TryGetProperty(feld, out var wert);
            Assert.That(istDa, Is.EqualTo(imDokument), $"{weg}: {feld} steht genau, wo das Dokument es belegt");
            if (!istDa)
            {
                continue;
            }

            Assert.That(wert.ValueKind, Is.EqualTo(JsonValueKind.String), $"{weg} {feld}");
            Assert.That(wert.GetString(), Is.EqualTo(erwartet.GetString()), $"{weg}: {feld} gleich dem Dokument");
            Assert.That(Kurzformfelder.Vorrat(feld), Does.Contain(wert.GetString()), $"{weg} {feld}: Wert nicht im Wertevorrat");
        }

        var methode = Text(eintrag, "methode");
        var istLesend = Lesemethoden.Contains(methode);
        var hatWirkung = eintrag.TryGetProperty("wirkung", out var wirkung);
        Assert.That(hatWirkung, Is.True, $"{weg}: jeder Weg trägt eine Wirkung, auch jeder lesende (ADR-0089)");
        var stufeNoetig = Text(eintrag, "wirkung") is "board" or "aufgabe";
        Assert.That(eintrag.TryGetProperty("mindeststufe", out _), Is.EqualTo(stufeNoetig), $"{weg}: Mindeststufe genau an Board- und Aufgabenwegen");
        if (istLesend)
        {
            Assert.That(eintrag.TryGetProperty("nachtragsstufe", out _), Is.False, $"{weg}: ein lesender Weg trägt keine Nachtragsstufe");
            var lesestufe = eintrag.TryGetProperty("mindeststufe", out var stufe) ? stufe.GetString() : "eingeladen";
            var erwartet = "eingeladen";
            if (LesewegeFuerAdministratoren.Any(pfad => BeschreibungApi.OhneRoutenbedingung(weg).Contains(pfad, StringComparison.Ordinal)))
            {
                erwartet = "administrator";
            }

            Assert.That(lesestufe, Is.EqualTo(erwartet), $"{weg}: die Lesestufe des Wegs (nur Rechte und Löschfolgen verlangen administrator, jeder andere lesende Weg eingeladen)");
        }

        var kenntDenPfad = eintrag.TryGetProperty("pfad", out _);
        if (kenntDenPfad && eintrag.TryGetProperty("nachtragsstufe", out _))
        {
            Assert.That(BeschreibungApi.WegeMitNachtrag, Does.Contain((methode, Text(eintrag, "pfad"))), $"{weg}: Nachtragsstufe nur an den Wegen mit Nachtrag");
        }
    }

// A00144 ohne `GET /index.html`: die Startseite liegt außerhalb von /api und steht nicht in der Beschreibung (die Startprüfung kennt sie); aufgabe 4 mit dem Verlauf der Karte (I0113).
    public static readonly IReadOnlyDictionary<string, int> LesewegeJeWirkung = new Dictionary<string, int>
    {
        ["board"] = 12, ["aufgabe"] = 4, ["sichtbare"] = 4, ["instanz"] = 6, ["offen"] = 9, ["eigen"] = 2, ["anonym"] = 5
    };

    private static string Feld(JsonElement eintrag, string feld)
    {
        var istDa = eintrag.TryGetProperty(feld, out var wert);
        if (!istDa)
        {
            return "";
        }

        var text = wert.GetString();
        if (text is null)
        {
            return "";
        }

        return text;
    }

    public async Task PruefeWirkungInAllenFormenAsync()
    {
        var kurz = BeschreibungApi.LiesJson(await _api.ListeAsync()).GetProperty("endpunkte").EnumerateArray().ToArray();
        var voll = (await _api.VollformWurzelAsync()).GetProperty("endpunkte").EnumerateArray().ToArray();
        var dokument = OperationenAus(await _api.DokumentAsync());
        Assert.That(kurz.Length, Is.GreaterThan(100), "Positivkontrolle: die Wege wurden gelesen");
        var lesewege = kurz.Where(eintrag => Lesemethoden.Contains(Text(eintrag, "methode"))).ToArray();
        Assert.That(lesewege.Select(eintrag => Feld(eintrag, "wirkung")), Has.All.Not.Empty, "jeder lesende Weg trägt eine Wirkung");
        Assert.That(lesewege.GroupBy(eintrag => Feld(eintrag, "wirkung")).ToDictionary(gruppe => gruppe.Key, gruppe => gruppe.Count()),
            Is.EqualTo(LesewegeJeWirkung), "Inventar der lesenden Wege der Beschreibung (A00144: 42 im Programm, ohne die Startseite 41; I0035 +2, I0043 +1, I0113 +1; I0074 +1)");
        var schreibwege = kurz.Where(eintrag => !Lesemethoden.Contains(Text(eintrag, "methode"))).ToArray();
        Assert.That(schreibwege.Length, Is.GreaterThanOrEqualTo(76), "Positivkontrolle: die Schreibwege wurden gelesen");
        Assert.That(schreibwege.Count(eintrag => Feld(eintrag, "wirkung") == "board"), Is.GreaterThanOrEqualTo(24), "Boardwege");
        Assert.That(schreibwege.Count(eintrag => Feld(eintrag, "wirkung") == "aufgabe"), Is.GreaterThanOrEqualTo(16), "Aufgabenwege");
        Assert.That(schreibwege.Select(WegAus), Does.Contain(("POST", BeschreibungApi.Bewegungsroute)));

        foreach (var eintrag in kurz)
        {
            PruefeWirkungsfelder(eintrag, dokument[WegAus(eintrag)], WegAus(eintrag).ToString());
        }

        for (var index = 0; index < kurz.Length; index++)
        {
            foreach (var feld in Wirkungsfeldnamen)
            {
                var inKurz = kurz[index].TryGetProperty(feld, out var kurzwert) ? kurzwert.GetString() : null;
                var inVoll = voll[index].TryGetProperty(feld, out var vollwert) ? vollwert.GetString() : null;
                Assert.That(inVoll, Is.EqualTo(inKurz), $"{WegAus(kurz[index])} {feld}: Vollform gleich Kurzform");
            }
        }

        var bewegen = BeschreibungApi.LiesJson(await _api.ListeAsync(Endpunktgrenzen.Einzelheitenabfrage(BeschreibungApi.Bewegungsroute)))
            .GetProperty("operationen").EnumerateArray().Single();
        Assert.That(Text(bewegen, "wirkung"), Is.EqualTo("board"));
        Assert.That(Text(bewegen, "mindeststufe"), Is.EqualTo("bearbeiten"));
        Assert.That(Text(bewegen, "nachtragsstufe"), Is.EqualTo("administrator"));
        var titel = kurz.Single(eintrag => WegAus(eintrag) == ("PUT", BeschreibungApi.Boardtitelweg));
        Assert.That((Text(titel, "wirkung"), Text(titel, "mindeststufe")), Is.EqualTo(("board", "administrator")));
        Assert.That(titel.TryGetProperty("nachtragsstufe", out _), Is.False);
        var nachtragswege = kurz.Where(eintrag => eintrag.TryGetProperty("nachtragsstufe", out _)).Select(WegAus);
        Assert.That(nachtragswege, Is.EquivalentTo(BeschreibungApi.WegeMitNachtrag));
    }

    public async Task PruefeWirkungsspalteDerSeiteAsync()
    {
        var seite = await _api.SichtAsync(2);
        Assert.That(seite.Inhalt, Does.Contain("""<th scope="col">Wirkung</th>"""));
        Assert.That(seite.Inhalt, Does.Contain("board ab administrator"));
        Assert.That(seite.Inhalt, Does.Contain("board ab bearbeiten, Nachtrag administrator"));
        Assert.That(seite.Inhalt, Does.Contain("aufgabe ab bearbeiten"));
    }

    public async Task PruefeFesteListeDerWegeOhneBoardbezugAsync()
    {
        var kurz = BeschreibungApi.LiesJson(await _api.ListeAsync()).GetProperty("endpunkte").EnumerateArray().ToArray();
        var ohneBoardbezug = kurz.Where(eintrag => Feld(eintrag, "wirkung") is "eigen" or "offen" or "anonym")
            .ToDictionary(eintrag => $"{Text(eintrag, "methode")} {BeschreibungApi.OhneRoutenbedingung(Text(eintrag, "pfad"))}", eintrag => Text(eintrag, "wirkung"));
        Assert.That(ohneBoardbezug, Has.Count.EqualTo(12 + 9 + 2 + 5), "Positivkontrolle: die feste Liste hat 12 Schreibwege und 16 lesende Wege");
        var abweichungen = ohneBoardbezug.Where(weg => !FesteListe.TryGetValue(weg.Key, out var festgelegt) || festgelegt.Wirkung != weg.Value)
            .Select(weg => weg.Key + " " + weg.Value);
        Assert.That(abweichungen, Is.Empty, "jeder Weg mit eigen, offen oder anonym steht mit Grund in der festen Liste");
        Assert.That(FesteListe.Values.Select(eintrag => eintrag.Grund), Has.All.Not.Empty);
        Assert.That(FesteListe.Keys, Is.SubsetOf(ohneBoardbezug.Keys), "kein Eintrag der festen Liste ist verwaist");

        var mitBoardadresse = kurz.Where(eintrag => Text(eintrag, "pfad").Contains("{slug}", StringComparison.Ordinal)
            || Text(eintrag, "pfad").Contains("/aufgaben/{guid}", StringComparison.Ordinal)).ToArray();
        Assert.That(mitBoardadresse.Length, Is.GreaterThan(50), "Positivkontrolle: Wege mit Board- oder Aufgabenadresse");
        var versteckt = mitBoardadresse.Where(eintrag => !Lesemethoden.Contains(Text(eintrag, "methode")))
            .Where(eintrag => Feld(eintrag, "wirkung") is "eigen" or "offen" or "anonym")
            .Select(eintrag => $"{Text(eintrag, "methode")} {Text(eintrag, "pfad")}");
        Assert.That(versteckt, Is.EqualTo(new[] { "POST /api/boards/{slug}/benutzt" }), "nur die eigene Nutzungsmarke trägt eine Boardadresse ohne Boardwirkung");
        var versteckteLesewege = mitBoardadresse.Where(eintrag => Lesemethoden.Contains(Text(eintrag, "methode")))
            .Where(eintrag => Feld(eintrag, "wirkung") is "eigen" or "offen" or "anonym" or "instanz" or "sichtbare")
            .Select(eintrag => $"{Text(eintrag, "methode")} {Text(eintrag, "pfad")}");
        Assert.That(versteckteLesewege, Is.Empty, "kein lesender Weg mit Board- oder Aufgabenadresse trägt offen, eigen, anonym, instanz oder sichtbare");
        var mitBoardabfrage = kurz.Where(eintrag => Text(eintrag, "pfad") == "/api/ereignisse").ToArray();
        Assert.That(mitBoardabfrage, Has.Length.EqualTo(1), "Positivkontrolle: der Ereignisstrom steht in der Beschreibung");
        Assert.That(Feld(mitBoardabfrage[0], "wirkung"), Is.EqualTo("board"), "der Weg mit Boardabfrage trägt die Wirkung board");
    }
}
