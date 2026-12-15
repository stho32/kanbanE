using KanbanE.AcceptanceTests.Testsprache.Boards;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 F0121 B1535 (I0076): die Seite gegen einen verzögert antwortenden Fake — die Zeit zwischen Aktion und Antwort ist beobachtbar, Status und Inhalt der Antwort bestimmt der Test.
// Ebene: Browser mit abgefangener Anfrage statt Knotentest mit Attrappen-DOM (die Knotentests haben keine DOM-Umgebung; der Fake steht an der Netzgrenze, die Seite ist die echte).
public sealed partial class SpalteneinstellungenImBrowserTests
{
    private const int Wip = 0;
    private const int Notiz = 1;
    private const int Farbe = 2;
    private const int Eigentuemer = 3;
    private const int Trenner = 4;

    private static string Stand(int spalte, int? wip = null, string? notiz = null, string? farbe = null, string? eigentuemer = null, bool trenner = false) =>
        System.Text.Json.JsonSerializer.Serialize(new { id = spalte, einstellungen = new { wipGrenze = wip, notiz, farbe, eigentuemer, datumstrenner = trenner } });

    [Test]
    public async Task Wenn_die_Antwort_aussteht_dann_sendet_die_Seite_nur_das_Geaenderte_sperrt_die_Felder_und_zeigt_danach_den_Stand_der_Antwort_nicht_den_Wunsch()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, """{"wipGrenze":3,"notiz":"nur Fertiges"}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        var fake = await mi.FangeEinstellungenAbAsync();

        await mi.WaehleFarbeAsync("In Arbeit", "Rot");
        await fake.WarteAufAnfrageAsync(1);
        Assert.That(fake.Koerper, Is.EqualTo(new[] { """{"farbe":"red"}""" }), "genau ein Feld: das geänderte");
        await mi.SiehtEinenGesperrtenSendezustandAsync("In Arbeit");
        await mi.EigentuemerFeld("In Arbeit").SelectOptionAsync("human");
        await fake.BeantworteAsync(200, Stand(inArbeit, wip: 3, notiz: "nur Fertiges", farbe: "blue"));

        await Expect(mi.Farboption("In Arbeit", "Blau")).ToBeCheckedAsync();
        await Expect(mi.Farboption("In Arbeit", "Rot")).Not.ToBeCheckedAsync();
        await Expect(mi.EigentuemerFeld("In Arbeit")).ToHaveValueAsync(""); // die zweite Änderung während des Sendens ging nicht hinaus, die Anzeige gilt dem Stand der Antwort
        await mi.SiehtDieSendesperreGeloestAsync("In Arbeit");

        await mi.NotizFeld("In Arbeit").FillAsync("");
        await mi.NotizFeld("In Arbeit").PressAsync("Enter");
        await fake.WarteAufAnfrageAsync(2);
        await fake.BeantworteAsync(200, Stand(inArbeit, wip: 3, farbe: "blue"));
        await Expect(mi.NotizFeld("In Arbeit")).ToHaveValueAsync("");
        await Expect(mi.WipFeld("In Arbeit")).ToHaveValueAsync("3");
        Assert.That(fake.Koerper, Is.EqualTo(new[] { """{"farbe":"red"}""", """{"notiz":null}""" }), "die Änderung während des Sendens ging nicht hinaus; die leere Notiz sendet null");
    }

    [Test]
    public async Task Wenn_der_Server_je_Feld_mit_400_antwortet_dann_steht_die_Meldung_in_Worten_am_Feld_und_die_Eingabe_bleibt()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        var fake = await mi.FangeEinstellungenAbAsync();
        const string spalte = "In Arbeit";

        var lauf = 0;
        foreach (var (code, text) in new[]
                 {
                     ("spalte.wip-ungueltig", "Gib eine ganze Zahl von 1 bis 9999 ein oder lass das Feld leer."),
                     ("spalte.notiz-leer", "Gib mehr als Leerzeichen ein oder leere das Feld."),
                     ("spalte.notiz-ungueltig", "Verwende nur eine Zeile ohne Steuerzeichen."),
                     ("spalte.notiz-zu-lang", "Kürze die Notiz auf höchstens 200 Zeichen.")
                 })
        {
            var feld = code.StartsWith("spalte.wip", StringComparison.Ordinal) ? mi.WipFeld(spalte) : mi.NotizFeld(spalte);
            var nr = code.StartsWith("spalte.wip", StringComparison.Ordinal) ? Wip : Notiz;
            var wert = nr == Wip ? "7" : $"x{lauf++}";
            await feld.FillAsync(wert);
            await feld.PressAsync("Enter");
            await fake.BeantworteAsync(400, $$"""{"fehler":"{{code}}"}""");

            await mi.SiehtDieMeldungAmFeldAsync(spalte, nr, text);
            await Expect(feld).ToHaveValueAsync(wert);
            await Expect(feld).ToHaveAttributeAsync("aria-invalid", "true");
            await Expect(feld).ToBeFocusedAsync();
            await mi.SiehtDasFeldMitMeldungVerknuepftAsync(feld, spalte, nr);
        }

        await mi.WaehleFarbeAsync(spalte, "Rot");
        await fake.BeantworteAsync(400, """{"fehler":"spalte.farbe-ungueltig"}""");
        await mi.SiehtDieMeldungAmFeldAsync(spalte, Farbe, "Wähle eine Farbe aus der Liste.");

        await mi.EigentuemerFeld(spalte).SelectOptionAsync("human");
        await fake.BeantworteAsync(400, """{"fehler":"spalte.eigentuemer-ungueltig"}""");
        await mi.SiehtDieMeldungAmFeldAsync(spalte, Eigentuemer, "Wähle „Mensch“ oder „–“.");

        await mi.TrennerSchalter(spalte).CheckAsync();
        await fake.BeantworteAsync(400, """{"fehler":"spalte.datumstrenner-ungueltig"}""");
        await mi.SiehtDieMeldungAmFeldAsync(spalte, Trenner, "Schalte den Datums-Trenner ein oder aus.");
        Assert.That(await mi.Seitentext(), Does.Not.Contain("Schalte die Datums-Trenner"), "die Pluralform steht nirgends (PO #76 Artboard-Freigabe 4)");
        Assert.That(fake.Koerper, Has.Count.EqualTo(7), "genau eine Anfrage je Handlung");
    }

    [Test]
    public async Task Wenn_der_Server_mit_403_antwortet_dann_wird_die_Seite_zur_Meldung_kein_Recht_mit_Weg_zurueck_zum_Board()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        var fake = await mi.FangeEinstellungenAbAsync();

        await mi.WipFeld("In Arbeit").FillAsync("4");
        await mi.WipFeld("In Arbeit").PressAsync("Enter");
        await fake.BeantworteAsync(403, """{"fehler":"recht.fehlt"}""");

        await mi.SiehtKeinRechtMitWegZurueckAsync();
    }

    [Test]
    public async Task Wenn_der_Server_mit_404_antwortet_dann_sagt_die_Seite_die_Spalte_sei_weg_und_liest_die_Spalten_neu()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        var fake = await mi.FangeEinstellungenAbAsync();
        var lesungen = mi.Boardlesungen("entwicklung");

        await mi.NotizFeld("Erledigt").FillAsync("weg");
        await mi.NotizFeld("Erledigt").PressAsync("Enter");
        await fake.BeantworteAsync(404, """{"fehler":"spalte.nicht-gefunden"}""");

        await Expect(mi.SpaltenFehler).ToHaveTextAsync("Spalte nicht gefunden. Die Liste wurde aktualisiert.");
        await Expect(mi.SpaltenFehler).ToBeFocusedAsync();
        Assert.That(mi.Boardlesungen("entwicklung"), Is.GreaterThan(lesungen), "die Spalten wurden neu gelesen");
    }
}
