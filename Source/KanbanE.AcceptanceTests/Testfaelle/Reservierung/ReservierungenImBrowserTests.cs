using KanbanE.AcceptanceTests.Testsprache.Boards;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Reservierung;

// R00165 (I0074, F0153; B1777–B1782), Angriffsmatrix I0074 G1–G8, H5: das Eigene des Browsers — Schloss ohne Neuladen nach einem Weckruf, Zugang und Fenster, Freigeben mit dem gesehenen Beginn,
// Ansage, Fokus, Fremdtext nur als Text, ohne Bearbeiten-Recht kein „Freigeben“, 320 px mit Bedienzielen ab 44 px. Die Regeln selbst laufen in den Tests der Interactors und der API.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class ReservierungenImBrowserTests
{
    [Test]
    public async Task US2_Wenn_eine_Reservierung_nach_dem_Oeffnen_entsteht_dann_zeigt_der_Weckruf_Schloss_und_Zugang_ohne_Neuladen_und_Freigeben_hebt_sie_auf()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (0)");
        await Expect(ansicht.Schloesser).ToHaveCountAsync(0);

        await welt.GegebenReserviertAsync(karte, "lauf-7", TimeSpan.FromHours(2));
        // Ein Weckruf vor dem Anschluss des Stroms geht verloren (der Strom liefert nichts nach); der Weckruf wird wiederholt, bis die Sicht ihn verarbeitet hat.
        for (var versuch = 0; versuch < 6 && await ansicht.ZugangstextAsync() != "Reservierungen (1)"; versuch++)
        {
            await welt.WeckeAsync(karte, versuch == 0 ? "Login reparieren heute" : "Login reparieren heute " + versuch);
            await Task.Delay(1500);
        }

        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (1)");
        await Expect(ansicht.Schloesser).ToHaveCountAsync(1);
        await Expect(ansicht.Schloesser.First).ToContainTextAsync("tk");
        await Expect(ansicht.Schloesser.First).ToHaveAttributeAsync("aria-label", new System.Text.RegularExpressions.Regex(
            @"^Reserviert von Tom Kraus \(tk\) · Instanz lauf-7 · seit \d\d:\d\d(?:| \d\d\.\d\d\.\d{4}) · läuft ab \d\d\.\d\d\.\d{4} \d\d:\d\d$"));
        await Expect(ansicht.Schloesser.First).ToHaveAttributeAsync("title", new System.Text.RegularExpressions.Regex("^Reserviert von Tom Kraus"));

        await ansicht.OeffneAsync();
        await Expect(ansicht.Fenster).ToBeVisibleAsync();
        await Expect(ansicht.Zeilen).ToHaveCountAsync(1);
        await Expect(ansicht.Zeilen.First).ToContainTextAsync("Tom Kraus (tk)");
        await Expect(ansicht.Zeilen.First).ToContainTextAsync("lauf-7");
        await Expect(ansicht.Freigeben).ToHaveAttributeAsync("aria-label", new System.Text.RegularExpressions.Regex(@"^Reservierung an .+ freigeben$"));

        await ansicht.Freigeben.ClickAsync();

        await Expect(ansicht.Ansage).ToContainTextAsync("freigegeben.");
        await Expect(ansicht.Ansage).ToContainTextAsync("„Login reparieren heute");
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (0)");
        await Expect(ansicht.Schloesser).ToHaveCountAsync(0);
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        await Expect(ansicht.Zugang).ToBeFocusedAsync();
    }

    [Test]
    public async Task G6_Wenn_jb_eingeladen_ist_dann_sieht_er_Schloss_und_Liste_ohne_Freigeben()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await welt.GegebenReserviertAsync(karte, "lauf-7", TimeSpan.FromHours(1));
        await using var seite = await welt.WennOeffnetAsync("jb");
        var ansicht = seite.Reservierungen;

        await Expect(ansicht.Schloesser).ToHaveCountAsync(1);
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (1)");
        await ansicht.OeffneAsync();

        await Expect(ansicht.Zeilen).ToHaveCountAsync(1);
        await Expect(ansicht.Freigeben).ToHaveCountAsync(0);
    }

    [Test]
    public async Task G1_G8_Wenn_Name_und_Titel_Markup_tragen_dann_stehen_sie_an_jeder_Stelle_nur_als_Text()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        const string name = "<img src=x onerror=alert(1)>\"' onmouseover=x";
        const string titel = "</td><svg onload=alert(1)>javascript:x";
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await welt.BenenneKarteAsync(karte, titel);
        await welt.BenenneTomAsync(name, "tk");
        await welt.GegebenReserviertAsync(karte, "lauf-7", TimeSpan.FromHours(1));
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;

        await Expect(ansicht.Schloesser).ToHaveCountAsync(1);
        await Expect(ansicht.Schloesser.First).ToHaveAttributeAsync("aria-label", new System.Text.RegularExpressions.Regex("Reserviert von " + System.Text.RegularExpressions.Regex.Escape(name)));
        await ansicht.OeffneAsync();
        await Expect(ansicht.Zeilen).ToHaveCountAsync(1);
        await Expect(ansicht.Zeilen.First).ToContainTextAsync(name);
        await Expect(ansicht.Zeilen.First).ToContainTextAsync("lauf-7");
        await Expect(ansicht.Zeilen.First.Locator("a")).ToHaveTextAsync("#1 " + titel);
        await Expect(ansicht.Zeilen.First.Locator("a")).ToHaveAttributeAsync("href", new System.Text.RegularExpressions.Regex(@"^#/board/entwicklung/aufgabe/[0-9a-f-]{36}$"));
        await Expect(ansicht.Freigeben).ToHaveAttributeAsync("aria-label", "Reservierung an #1 freigeben");

        await ansicht.Freigeben.ClickAsync();

        await Expect(ansicht.Ansage).ToHaveTextAsync("Reservierung an #1 „" + titel + "“ freigegeben.");
        Assert.That(await ansicht.FremdeElementeAsync(), Is.Zero, "die Abtastung aller Stellen findet keine neuen Elemente und keine Ereignis-Handler");
    }

    [Test]
    public async Task G4_Wenn_die_Reservierung_inzwischen_uebernommen_wurde_dann_sagt_der_Alarm_geaendert_und_die_Liste_zeigt_die_neue_Lage()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await welt.GegebenReserviertAsync(karte, "lauf-7", TimeSpan.FromHours(3));
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;
        await ansicht.OeffneAsync();
        await Expect(ansicht.Zeilen.First).ToContainTextAsync("lauf-7");

        await welt.UebernimmtAsync(karte, "lauf-8", TimeSpan.FromHours(1));
        await ansicht.Freigeben.ClickAsync();

        await Expect(ansicht.Meldung).ToHaveTextAsync("Die Reservierung hat sich inzwischen geändert. Es wurde nichts freigegeben, die Liste ist aktualisiert.");
        await Expect(ansicht.Zeilen.First).ToContainTextAsync("lauf-8");
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), "nichts wurde freigegeben");
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (1)");
    }

    [Test]
    public async Task E_Wenn_keine_Reservierung_besteht_dann_nennt_das_Fenster_es_und_Schliessen_fuehrt_zum_Zugang_zurueck()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        await welt.GegebenKarteAsync("Login reparieren");
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;

        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (0)");
        await ansicht.OeffneAsync();
        await Expect(ansicht.Inhalt).ToContainTextAsync("Keine Reservierungen auf diesem Board.");
        await Expect(ansicht.Fenster).ToContainTextAsync("Eine Reservierung hält 24 Stunden. Agenten lassen reservierte Karten beim Ziehen aus.");
        await ansicht.Schliessen.ClickAsync();

        await Expect(ansicht.Fenster).Not.ToBeVisibleAsync();
        await Expect(ansicht.Zugang).ToBeFocusedAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task G7_Am_Handy_mit_320_Pixeln_laufen_Schloss_und_Fenster_nicht_ueber_und_die_Bedienziele_haben_44_Pixel(bool dunkel)
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await welt.BenenneTomAsync("Qualitätssicherung <Team> für barrierefreie Webanwendungen", "tk");
        await welt.GegebenReserviertAsync(karte, "pruefung-12345678901234567890123456789012345678901234567890abcde", TimeSpan.FromHours(1));
        await using var seite = await welt.WennOeffnetAsync("mi", breite: 320, dunkel: dunkel);
        var ansicht = seite.Reservierungen;

        await Expect(ansicht.Schloesser).ToHaveCountAsync(1);
        await ansicht.OeffneAsync();
        await Expect(ansicht.Zeilen).ToHaveCountAsync(1);
        var masse = await ansicht.MasseAsync();

        Assert.That(masse[0], Is.LessThanOrEqualTo(0), "kein Überlauf nach rechts");
        Assert.That(masse[1], Is.GreaterThanOrEqualTo(44), "Bedienziele ab 44 px");
    }

    [Test]
    public async Task A_Wenn_der_Ablauf_ohne_Zutun_erreicht_wird_dann_verschwinden_Schloss_und_Zeile_beim_Nachlesen_ohne_Meldung()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await welt.GegebenReserviertAsync(karte, "lauf-7", TimeSpan.FromHours(24) - TimeSpan.FromSeconds(25));
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;
        await Expect(ansicht.Schloesser).ToHaveCountAsync(1);
        await ansicht.OeffneAsync();
        await Expect(ansicht.Zeilen).ToHaveCountAsync(1);

        await Expect(ansicht.Zeilen).ToHaveCountAsync(0, new() { Timeout = 60_000 });

        await Expect(ansicht.Inhalt).ToContainTextAsync("Keine Reservierungen auf diesem Board.");
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (0)");
        await Expect(ansicht.Schloesser).ToHaveCountAsync(0);
        await Expect(ansicht.Meldung).ToHaveCountAsync(0);
        await Expect(ansicht.Ansage).ToHaveTextAsync(string.Empty);
    }
}
