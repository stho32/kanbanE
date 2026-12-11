using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// I0034 (R00112, ADR-0073): jede Abweisung unter /api ist {fehler}. Die Welt ist die eingerichtete Instanz der Karte #195:
// mi mit Sitzung und Key „factory“, Board „Entwicklung“ mit Spalte, Board „Personal“ ohne Recht für mi, Superadmin.
internal sealed partial class Fehlerform : IAsyncDisposable
{
    public const string SpalteUngueltig = "{\"fehler\":\"spalte.ungueltig\"}";
    public const string BoardNichtGefunden = "{\"fehler\":\"board.nicht-gefunden\"}";
    private const string Kartenweg = "/api/boards/{0}/spalten/{1}/karten";

    // Alles, was keine kanonische ASCII-Ziffernfolge von 1 bis 2147483647 ist (Angriffsmatrix A1 bis A3), roh im Pfad.
    public static readonly IReadOnlyList<string> UngueltigeSpalten =
    [
        "abc", "a1", "1a", "1.0", "1,0", "1e0", "0x1", "1_000", "NaN", "null", "true", "MARKE-1-abc",
        "0", "01", "007", "-1", "+1", "%2B1", "%201", "1%20", "%091", "%EF%BC%91", "%D9%A1", "1%CC%81",
        "2147483648", "4294967296", "99999999999999999999"
    ];

    private readonly FalscheMethode _welt;

    private Fehlerform(FalscheMethode welt)
    {
        _welt = welt;
    }

    public static async Task<Fehlerform> GegebenDieEingerichteteInstanzAsync()
    {
        return new Fehlerform(await FalscheMethode.GegebenDieEingerichteteInstanzAsync());
    }

    public async Task DannIstJederFalscheSpaltenwertEinFormfehlerFuerKeyUndSitzungAsync()
    {
        var sitzung = await _welt.MiAsync();
        var spalten = UngueltigeSpalten.Concat([new string('7', 300), new string('7', 5000)]);
        foreach (var wert in spalten)
        {
            var mitKey = await _welt.RufeRohAsync("GET", Pfad("entwicklung", wert), autorisierung: _welt.Bearer);
            var mitSitzung = await _welt.RufeRohAsync("GET", Pfad("entwicklung", wert), sitzung);
            PruefeFormfehler(mitKey, $"Key, Spalte {Kurz(wert)}");
            PruefeFormfehler(mitSitzung, $"Sitzung, Spalte {Kurz(wert)}");
        }
    }

    public async Task DannSindZahlenMitUmwegUndGrenzfaelleKeineFormfehlerAsync()
    {
        var mi = await _welt.MiAsync();
        var referenz = await _welt.RufeRohAsync("GET", Pfad("entwicklung", "1"), mi);
        Assert.That(referenz.Status, Is.EqualTo(200), Encoding.UTF8.GetString(referenz.Koerper));

        var kodiert = await _welt.RufeRohAsync("GET", Pfad("entwicklung", "%31"), mi);
        Assert.That((kodiert.Status, kodiert.Koerper), Is.EqualTo((200, referenz.Koerper)), "%31 ist die Zahl 1");
        foreach (var wert in new[] { "999", "2147483647" })
        {
            var antwort = await _welt.RufeRohAsync("GET", Pfad("entwicklung", wert), mi);
            Assert.That(antwort.Status, Is.EqualTo(404), wert);
            Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo(BoardNichtGefunden), $"Spalte {wert} fehlt wie bisher");
        }
    }

    public async Task DannHaengtDerFormfehlerNurAmWertNichtAmBoardNichtAmRechtAsync()
    {
        var sitzungen = new (string Name, string? Cookie, string? Ausweis)[]
        {
            ("mi", await _welt.MiAsync(), null), ("key", null, _welt.Bearer), ("superadmin", _welt.Superadmin, null)
        };
        foreach (var wert in UngueltigeSpalten)
        {
            foreach (var (name, cookie, ausweis) in sitzungen)
            {
                var sichtbar = await _welt.RufeRohAsync("GET", Pfad("entwicklung", wert), cookie, ausweis);
                var unsichtbar = await _welt.RufeRohAsync("GET", Pfad("personal", wert), cookie, ausweis);
                var fehlend = await _welt.RufeRohAsync("GET", Pfad("gibt-es-nicht", wert), cookie, ausweis);
                PruefeFormfehler(sichtbar, $"{name}, entwicklung, {Kurz(wert)}");
                foreach (var anderes in new[] { unsichtbar, fehlend })
                {
                    Assert.That(anderes.Status, Is.EqualTo(sichtbar.Status), $"{name}, {Kurz(wert)}");
                    Assert.That(anderes.Koerper, Is.EqualTo(sichtbar.Koerper), $"{name}, {Kurz(wert)}");
                    Assert.That(anderes.VergleichbareKopfzeilen, Is.EqualTo(sichtbar.VergleichbareKopfzeilen), $"{name}, {Kurz(wert)}");
                }
            }
        }
    }

    public async Task DannGehtDiePfadformVorDenAbfragewertenUndBleibtDieFormDerAbfrageVorDerSichtbarkeitAsync()
    {
        var mi = await _welt.MiAsync();
        foreach (var abfrage in new[] { "?limit=0", "?limit=abc", "?nach=x", "?limit=1&limit=2", "?nach=", "?nach=x&nach=y" })
        {
            var antwort = await _welt.RufeRohAsync("GET", Pfad("entwicklung", "abc") + abfrage, mi);
            PruefeFormfehler(antwort, $"abc{abfrage}");
        }

        foreach (var slug in new[] { "entwicklung", "personal", "gibt-es-nicht" })
        {
            var antwort = await _welt.RufeRohAsync("GET", Pfad(slug, "1") + "?limit=0", mi);
            Assert.That(antwort.Status, Is.EqualTo(400), slug);
            Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo("{\"fehler\":\"lesen.limit-ungueltig\"}"), $"{slug}: Format vor Sichtbarkeit");
        }
    }

    public async Task DannBleibtDieMethodeVorDerFormDerSpalteAsync()
    {
        var mi = await _welt.MiAsync();
        foreach (var methode in new[] { "POST", "PUT", "PATCH", "DELETE" })
        {
            foreach (var wert in new[] { "abc", "1" })
            {
                FalscheMethode.Pruefe405(await _welt.RufeRohAsync(methode, Pfad("entwicklung", wert), mi), "GET", $"{methode} mit Spalte {wert}");
            }
        }
    }

    public async Task DannNenntDieBeschreibungDenFormfehlerUnter400Async()
    {
        var dokument = await new BeschreibungApi(_welt.Instanz).DokumentAsync();
        var pfad = dokument.GetProperty("paths").GetProperty("/api/boards/{slug}/spalten/{id}/karten");
        var beschreibung = pfad.GetProperty("get").GetProperty("responses").GetProperty("400").GetProperty("description").GetString();
        Assert.That(beschreibung!.Split(" | "), Does.Contain("spalte.ungueltig"));
    }

    public async Task WennDerServerGeordnetBeendetWirdAsync()
    {
        await _welt.Instanz.BeendeGeordnetAsync();
    }

    public IReadOnlyList<Protokollzeile> AbweisungenMitGrund(string grund) =>
        _welt.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("grund") == grund).ToList();

    public async Task<string> MiAsync() => await _welt.MiAsync();

    public Task<Rohantwort> RufeRohAsync(string methode, string ziel, string? cookie = null, string? autorisierung = null) =>
        _welt.RufeRohAsync(methode, ziel, cookie, autorisierung);

    public string Bearer => _welt.Bearer;

    public string Superadmin => _welt.Superadmin;

    public static string Pfad(string slug, string spalte) => string.Format(System.Globalization.CultureInfo.InvariantCulture, Kartenweg, slug, spalte);

    public async ValueTask DisposeAsync()
    {
        await _welt.DisposeAsync();
    }

    private static void PruefeFormfehler(Rohantwort antwort, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(400), $"{wofuer}: {Encoding.UTF8.GetString(antwort.Koerper)}");
        Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo(SpalteUngueltig), wofuer);
        Assert.That(antwort.Kopfzeilen, Does.Contain("content-type: application/json; charset=utf-8"), wofuer);
    }

    private static string Kurz(string wert) => wert.Length > 40 ? $"{wert[..10]}… ({wert.Length} Zeichen)" : wert;
}
