using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Einrichtungsseite
{
    internal Sendemaske Sendemaske => new(_seite);
}

internal sealed partial class Sendemaske
{
    private const string Infopfad = "/api/boards/entwicklung/info";
    private const string Infoeditor = "#info-editor";
    private const string Infomeldung = "#info-schreibmeldung";
    private const string Meinefassung = "23b Meine Fassung speichern";
    // „Meine Fassung speichern“ liest zuerst den aktuellen Stand (GET) und schreibt dann (PUT): beide Abschnitte sind gesperrt.
    private const string LadenZusatz = " (Laden vor dem Speichern)";
    private const string Abmeldefehler = "#abmeldefehler";
    private const string ErneutAbmelden = "#abmelden-erneut";
    private const string Pfadfeld = "#ablageordner-neuer-pfad";
    private const string EigeneRechtezeile = "#rechte-liste [data-kuerzel=mi]";

    private sealed record WeitererWeg(Weg Sendeweg, string Fehlerfokus, string Fehlermeldung);

    private static WeitererWeg[] WeitereWege =>
    [
        new(new("19 Einrichtung", "", "#einrichtung", "#anlegen", "/api/einrichtung/superadmin", "POST", Enter, "#wiederholung"),
            "#passwort", "#festlegemeldung"),
        new(new("20 Ablage festlegen", "", "#ablage-formular", "#ablage-speichern", "/api/einrichtung/ablage", "POST", Enter, "#ablagepfad"),
            "#ablagepfad", "#ablage-meldung"),
        new(new("21 Anmelden", "", "#anmeldung", "#anmelden-knopf", "/api/sitzung", "POST", Enter, "#passwort-anmeldung"),
            "#passwort-anmeldung", "#anmeldemeldung"),
        new(new("22 Ordner ändern", "", "#ablageordner-formular", "#ablageordner-senden", "/api/ablage", "PUT", Enter, Pfadfeld),
            "#ablageordner-formular-meldung", "#ablageordner-formular-meldung"),
        new(Infoweg("23 Info-Text speichern", "#info-speichern", "PUT"), Infomeldung, Infomeldung),
        new(Infoweg(Meinefassung, "#info-meine-fassung", "PUT"), Infomeldung, Infomeldung),
        new(Infoweg(Meinefassung + LadenZusatz, "#info-meine-fassung", "GET"), Infomeldung, Infomeldung),
        new(Infoweg("23c Neuen Text laden", "#info-neuen-text", "GET"), Infomeldung, Infomeldung),
        new(new("24 Eigenes Recht entziehen", "", "#rechte-selbst-dialog", "#rechte-selbst-entziehen", "/api/boards/entwicklung/rechte/mi", "DELETE"),
            $"{EigeneRechtezeile} .rechte-entziehen", $"{EigeneRechtezeile} .rechte-zeilenfehler"),
        new(new("25 Abmelden erneut", "", Abmeldefehler, ErneutAbmelden, "/api/sitzung", "DELETE"), ErneutAbmelden, Abmeldefehler),
        new(new("26 Passwortpflicht abmelden", "", "#pflichtkopf", "#pflicht-abmelden", "/api/sitzung", "DELETE"), ErneutAbmelden, Abmeldefehler)
    ];

    private static Weg Infoweg(string name, string knopf, string methode) =>
        new(name, "", Infoeditor, knopf, Infopfad, methode, TabVerlaesstErlaubt: true);

    internal static IEnumerable<TestCaseData> WeitereSendefaelle()
    {
        foreach (var weitererWeg in WeitereWege)
        {
            var weg = weitererWeg.Sendeweg;
            yield return Fall(weg, Klick);
            if (weg.Eingabetaste is not null)
            {
                yield return Fall(weg, weg.Eingabetaste);
            }
        }
    }

    internal static IEnumerable<TestCaseData> InfoTabfaelle()
    {
        foreach (var weitererWeg in WeitereWege.Where(weg => weg.Sendeweg.TabVerlaesstErlaubt))
        {
            var name = weitererWeg.Sendeweg.Name;
            yield return new TestCaseData(name, "Tab").SetArgDisplayNames(name, "Tab");
            yield return new TestCaseData(name, "Shift+Tab").SetArgDisplayNames(name, "Umschalt+Tab");
        }
    }

    internal Task TippeErstenAblageordnerAsync(string ordner) => FuelleAsync("#ablagepfad", ordner);

    internal async Task TippeAnmeldedatenAsync(string anmeldename, string passwort)
    {
        await FuelleAsync("#anmeldename-anmeldung", anmeldename);
        await FuelleAsync("#passwort-anmeldung", passwort);
    }

    internal async Task BereiteOrdnerwechselVorAsync(string ordner)
    {
        var ablage = new Ablageansicht(seite);
        await ablage.OeffneDirektAsync();
        await ablage.OeffneAenderungAsync();
        await FuelleAsync(Pfadfeld, ordner);
    }

    internal Task OeffneEntwicklungAsync() => OeffneRouteAsync("board/entwicklung");

    internal Task OeffneEntwicklungsrechteAsync() => OeffneRouteAsync("board/entwicklung/rechte");

    internal Task OeffneEigenenRechteentzugAsync() => KlickeAsync($"{EigeneRechtezeile} .rechte-entziehen");

    internal async Task ErzeugeInfokonfliktAsync(Func<Apianfrage, Task<Apiantwort>> sendeAlsSuperadmin)
    {
        const string neuerStand = """{"text":"Planung verschoben."}""";
        var antwort = await sendeAlsSuperadmin(new Apianfrage(HttpMethod.Put, Infopfad, neuerStand, "application/json"));
        Assert.That(antwort.Status, Is.EqualTo(200), "Der Superadmin setzt inzwischen einen neuen Text.");
        var info = new Boardinfo(seite);
        await info.ZeigtDenLivehinweisAsync();
        // Die echte zweite Schreibung würde zunächst vom Schreibabstand statt vom Versionskonflikt abgewiesen.
        await info.SpeichereMitKonfliktAsync();
        await Expect(seite.Locator("#info-meine-fassung")).ToBeVisibleAsync();
    }
}
