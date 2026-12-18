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
    [TestCase(false)]
    [TestCase(true)]
    public async Task US2_Wenn_eine_Reservierung_nach_dem_Oeffnen_entsteht_dann_zeigt_der_Weckruf_Schloss_und_Zugang_ohne_Neuladen_und_Freigeben_hebt_sie_auf(bool kurzNachMitternacht)
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (0)");
        await Expect(ansicht.Schloesser).ToHaveCountAsync(0);

        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        var beginn = await welt.GegebenReserviertAsync(karte, "lauf-7", TimeSpan.FromHours(2));
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var seit = TimeZoneInfo.ConvertTime(beginn, berlin);
        var ablauf = TimeZoneInfo.ConvertTime(beginn.AddHours(24), berlin);
        var jetztUtc = beginn.UtcDateTime;
        if (kurzNachMitternacht)
        {
            jetztUtc = TimeZoneInfo.ConvertTimeToUtc(ablauf.Date.AddMinutes(5), berlin);
        }

        await ansicht.StelleUhrAsync(jetztUtc);
        await welt.WeckeAsync(karte, "Login reparieren heute");

        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (1)");
        await Expect(ansicht.Schloesser).ToHaveCountAsync(1);
        await Expect(ansicht.Schloesser.First).ToContainTextAsync("tk");
        var heute = TimeZoneInfo.ConvertTimeFromUtc(jetztUtc, berlin).Date;
        var schlosstext = $"Reserviert von Tom Kraus (tk) · Instanz lauf-7 · seit {Zeitangabe(seit, heute)} · läuft ab {Zeitangabe(ablauf, heute)}";
        await Expect(ansicht.Schloesser.First).ToHaveAttributeAsync("aria-label", schlosstext);
        await Expect(ansicht.Schloesser.First).ToHaveAttributeAsync("title", schlosstext);

        await ansicht.OeffneAsync();
        await Expect(ansicht.Fenster).ToBeVisibleAsync();
        await Expect(ansicht.Zeilen).ToHaveCountAsync(1);
        await Expect(ansicht.Zeilen.First).ToContainTextAsync("Tom Kraus (tk)");
        await Expect(ansicht.Zeilen.First).ToContainTextAsync("lauf-7");
        await Expect(ansicht.Freigeben).ToHaveAttributeAsync("aria-label", new System.Text.RegularExpressions.Regex(@"^Reservierung an .+ freigeben$"));

        await ansicht.Freigeben.ClickAsync();

        await Expect(ansicht.Ansage).ToHaveTextAsync("Reservierung an #1 „Login reparieren heute“ freigegeben.");
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (0)");
        await Expect(ansicht.Schloesser).ToHaveCountAsync(0);
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        await Expect(ansicht.Zugang).ToBeFocusedAsync();
    }

    private static string Zeitangabe(DateTimeOffset zeit, DateTime heute)
    {
        if (zeit.Date == heute)
        {
            return zeit.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        }

        return zeit.ToString("dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);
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

    private const string GesehenerBeginn = "2026-12-15T08:00:00.1234567+00:00";

    private static string Zeile(Guid aufgabe, int nummer, string titel) => ("{\"aufgabe\":\"@A\",\"nummer\":{\"art\":\"eigen\",\"kreis\":\"entwicklung\",\"nummer\":@N,\"anzeige\":\"entwicklung#@N\"},"
        + "\"titel\":\"@T\",\"reservierung\":{\"person\":{\"kuerzel\":\"tk\",\"name\":\"Tom Kraus\"},\"instanz\":\"lauf-7\",\"beginn\":\"@B\",\"laeuftAb\":\"2026-12-16T08:00:00.1234567+00:00\"}}")
        .Replace("@A", aufgabe.ToString(), StringComparison.Ordinal).Replace("@N", nummer.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
        .Replace("@T", titel, StringComparison.Ordinal).Replace("@B", GesehenerBeginn, StringComparison.Ordinal);

    // Der Fake nennt die Liste vor jeder Antwort neu; ein Weckruf holt sie in die offene Sicht, bis sie den Fake gezeigt hat.
    private static async Task WeckeBisAsync(Reservierungen welt, Guid karte, Microsoft.Playwright.ILocator zugang, string erwartet)
    {
        for (var versuch = 0; versuch < 8 && await zugang.TextContentAsync() != erwartet; versuch++)
        {
            await welt.WeckeAsync(karte, "Login " + versuch);
            await Task.Delay(1500);
        }
    }

    [Test]
    public async Task Z1_Wenn_mehr_als_50_Reservierungen_bestehen_dann_zeigt_das_Fenster_50_von_53_und_Weitere_laden_holt_den_Rest_ohne_Zaehlung()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;
        var erste = string.Join(',', Enumerable.Range(1, 50).Select(nr => Zeile(Guid.NewGuid(), nr, "Karte " + nr)));
        var rest = string.Join(',', Enumerable.Range(51, 3).Select(nr => Zeile(Guid.NewGuid(), nr, "Karte " + nr)));
        var angefragt = new List<string>();
        await ansicht.FakeListeAsync(anfrage =>
        {
            angefragt.Add(anfrage.Url);
            return anfrage.Url.Contains("nach=", StringComparison.Ordinal) ? (200, $$"""{"anzahl":53,"reservierungen":[{{rest}}],"weiter":null}""")
                : (200, $$"""{"anzahl":53,"reservierungen":[{{erste}}],"weiter":"WEITER-1"}""");
        });
        await WeckeBisAsync(welt, karte, ansicht.Zugang, "Reservierungen (53)");

        await ansicht.OeffneAsync();

        await Expect(ansicht.Zeilen).ToHaveCountAsync(50);
        await Expect(ansicht.Inhalt).ToContainTextAsync("50 von 53");
        await ansicht.Inhalt.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Weitere laden" }).ClickAsync();
        await Expect(ansicht.Zeilen).ToHaveCountAsync(53);
        await Expect(ansicht.Inhalt).Not.ToContainTextAsync("von 53");
        await Expect(ansicht.Inhalt.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Weitere laden" })).ToHaveCountAsync(0);
        Assert.That(angefragt.Any(url => url.Contains("nach=WEITER-1", StringComparison.Ordinal) && url.Contains("limit=50", StringComparison.Ordinal)), Is.True, string.Join(" ", angefragt));
        await ansicht.Schliessen.ClickAsync();
        await Expect(ansicht.Zugang).ToBeFocusedAsync();
    }

    [Test]
    public async Task Z2_Wenn_das_Laden_fehlschlaegt_dann_steht_der_Wortlaut_mit_Erneut_versuchen_und_die_zweite_Lesung_zeigt_die_Liste()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        await welt.GegebenKarteAsync("Login reparieren");
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;
        await Expect(ansicht.Zugang).ToHaveTextAsync("Reservierungen (0)");
        await ansicht.FakeListeAsync(_ => (500, "{}"));
        // Das Board lädt die Liste, das Fenster zeigt nur den bereits geladenen Stand.
        await seite.NeuLadenAsync();
        await ansicht.OeffneAsync();

        await Expect(ansicht.Meldung).ToHaveTextAsync("Die Reservierungen konnten nicht geladen werden.", new() { Timeout = 15_000 });
        await ansicht.EntferneListenfakeAsync();
        await ansicht.Inhalt.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Erneut versuchen" }).ClickAsync();

        await Expect(ansicht.Inhalt).ToContainTextAsync("Keine Reservierungen auf diesem Board.");
        await Expect(ansicht.Meldung).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Z3_Wenn_das_Freigeben_verzoegert_antwortet_dann_ist_der_Knopf_gesperrt_und_der_Beginn_geht_unveraendert_zurueck_und_jede_Antwort_hat_ihren_Wortlaut()
    {
        await using var welt = await Reservierungen.GegebenAsync();
        var karte = await welt.GegebenKarteAsync("Login reparieren");
        await using var seite = await welt.WennOeffnetAsync("mi");
        var ansicht = seite.Reservierungen;
        var aufgabe = Guid.NewGuid();
        var koerper = $$"""{"anzahl":1,"reservierungen":[{{Zeile(aufgabe, 1, "Login")}}],"weiter":null}""";
        await ansicht.FakeListeAsync(_ => (200, koerper));
        await WeckeBisAsync(welt, karte, ansicht.Zugang, "Reservierungen (1)");
        await ansicht.OeffneAsync();
        var gesendet = new List<(string Url, string Methode, bool HatInstanzkopf)>();

        var faelle = new (int Status, string Koerper, string Wortlaut)?[]
        {
            (403, "{\"fehler\":\"recht.fehlt\"}", "Du darfst auf diesem Board keine Reservierungen freigeben."),
            (404, "{\"fehler\":\"aufgabe.nicht-gefunden\"}", "Diese Karte gibt es auf dem Board nicht mehr."),
            (409, "{\"fehler\":\"reservierung.geaendert\"}", "Die Reservierung hat sich inzwischen geändert. Es wurde nichts freigegeben, die Liste ist aktualisiert."),
            (409, "{\"fehler\":\"reservierung.vergeben\"}", "Die Karte ist inzwischen an eine andere Instanz vergeben. Die Liste ist aktualisiert."),
            (500, "{\"fehler\":\"x\"}", "Die Reservierung konnte nicht freigegeben werden."),
            null
        };
        foreach (var fall in faelle)
        {
            await ansicht.EntferneFreigabefakeAsync();
            await ansicht.FakeFreigabeAsync(800, anfrage =>
            {
                gesendet.Add((anfrage.Url, anfrage.Method, anfrage.Headers.ContainsKey("x-kanbane-instanz")));
                return fall is null ? null : (fall.Value.Status, fall.Value.Koerper);
            });

            await ansicht.Freigeben.ClickAsync();
            await Expect(ansicht.Freigeben).ToHaveTextAsync("Gibt frei …");
            await Expect(ansicht.Freigeben).ToBeDisabledAsync();
            var erwartet = fall?.Wortlaut ?? "Das Freigeben konnte nicht bestätigt werden. Die Reservierung kann trotzdem freigegeben sein.";

            await Expect(ansicht.Meldung).ToHaveTextAsync(erwartet);
            await Expect(ansicht.Zeilen).ToHaveCountAsync(1);
            await Expect(ansicht.Freigeben).ToHaveTextAsync("Freigeben");
        }

        Assert.That(gesendet, Has.Count.EqualTo(faelle.Length));
        Assert.That(gesendet.Select(g => g.Url).Distinct().Single(), Does.EndWith($"/api/aufgaben/{aufgabe}/reservierung?beginn=" + Uri.EscapeDataString(GesehenerBeginn)), "der gesehene Beginn geht unverändert zurück");
        Assert.That(gesendet.Select(g => g.Methode).Distinct().Single(), Is.EqualTo("DELETE"));
        Assert.That(gesendet.Any(g => g.HatInstanzkopf), Is.False, "nie mit Instanz-Kopf");
    }
}
