using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Berichte (R00130 F0096, Artboard D0008 #berichte): Treiber der Seite — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private ILocator Berichtedatum => _seite.Locator("#bb-datum");

    private ILocator Berichtespalte => _seite.Locator("#bb-spalte");

    public async Task OeffneBerichteUeberEinrichtenAsync()
    {
        await OeffneAllgemeinUeberEinrichtenAsync();
        await _seite.Locator("#allgemein-navigation").GetByRole(AriaRole.Link, new() { Name = "Berichte", Exact = true }).ClickAsync();
        await Assertions.Expect(_seite.Locator("#bb-inhalt")).ToBeVisibleAsync();
    }

    public async Task OeffneBerichtePerAdresseAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/berichte'; }}");
    }

    public async Task SiehtKeinenEinrichtenZugangAsync() =>
        await Assertions.Expect(_seite.GetByRole(AriaRole.Link, new() { Name = "Einrichten", Exact = true })).ToHaveCountAsync(0);

    public async Task SiehtKeinRechtBeiDenBerichtenAsync()
    {
        await Assertions.Expect(_seite.Locator("#bb-ueberschrift")).ToHaveTextAsync("Kein Recht");
        await Assertions.Expect(_seite.Locator("#bb-ueberschrift")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#bb-sperrtext")).ToHaveTextAsync("Du hast kein Recht, die Berichte dieses Boards einzurichten.");
        await Assertions.Expect(_seite.Locator("#bb-zum-board")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#bb-inhalt")).ToBeHiddenAsync();
    }

    public async Task SiehtDenBerichtsstandAsync(string datum, string auswahl)
    {
        await Assertions.Expect(Berichtedatum).ToHaveValueAsync(datum);
        await Assertions.Expect(Berichtespalte.Locator("option:checked")).ToHaveTextAsync(auswahl);
    }

    public async Task SiehtDieSpaltenauswahlAsync(params string[] optionen) =>
        await Assertions.Expect(Berichtespalte.Locator("option")).ToHaveTextAsync(optionen);

    public async Task GibtDasBerichtsdatumEinAsync(string text) => await Berichtedatum.FillAsync(text);

    public async Task SpeichertDasBerichtsdatumAsync() => await _seite.Locator("#bb-datum-senden").ClickAsync();

    public async Task SetztDasBerichtsdatumZurueckAsync() => await _seite.Locator("#bb-datum-zurueck").ClickAsync();

    public async Task WaehltDieErledigtspalteAsync(string name) => await Berichtespalte.SelectOptionAsync(new SelectOptionValue { Label = name });

    public async Task SpeichertDieErledigtspalteAsync() => await _seite.Locator("#bb-spalte-senden").ClickAsync();

    public async Task SetztDieErledigtspalteZurueckAsync() => await _seite.Locator("#bb-spalte-zurueck").ClickAsync();

    public async Task SiehtDenDatumsfehlerAsync(string text)
    {
        await Assertions.Expect(_seite.Locator("#bb-datum-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(Berichtedatum).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Berichtedatum).ToBeFocusedAsync();
    }

    public async Task SiehtDenSpaltenfehlerAsync(string text) => await Assertions.Expect(_seite.Locator("#bb-spalte-fehler")).ToHaveTextAsync(text);

    public async Task SiehtDenZukunftshinweisAsync(string text) => await Assertions.Expect(_seite.Locator("#bb-datum-zukunft")).ToHaveTextAsync(text);

    public async Task SiehtDenBerichtshinweisAsync(string text) => await Assertions.Expect(_seite.Locator("#bb-status")).ToHaveTextAsync(text);

    public async Task SpeichernIstOhneAenderungGesperrtAsync()
    {
        await Assertions.Expect(_seite.Locator("#bb-datum-senden")).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(_seite.Locator("#bb-spalte-senden")).ToHaveAttributeAsync("aria-disabled", "true");
    }

    public async Task ZuruecksetzenIstOhneWertGesperrtAsync()
    {
        await Assertions.Expect(_seite.Locator("#bb-datum-zurueck")).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(_seite.Locator("#bb-spalte-zurueck")).ToHaveAttributeAsync("aria-disabled", "true");
    }

    public async Task DieBerichteHabenKeinWaagrechtesScrollenAsync()
    {
        var breiter = await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(breiter, Is.False, "kein waagrechtes Scrollen auf der Seite „Berichte“");
    }

    // R00130 Kriterium 187, Tastatur: von „Rechnen ab“ bis „Zurücksetzen“ der zweiten Karte führt Tab in dieser Reihenfolge durch alle Bedienelemente,
    // jede Station trägt einen sichtbaren Fokusring (mindestens 4,5:1, 2 px, 2 px Abstand wie auf den übrigen Seiten).
    public async Task DieTastaturFuehrtInReihenfolgeDurchDieBedienelementeMitSichtbaremFokusAsync()
    {
        string[] soll = ["bb-datum", "bb-datum-senden", "bb-datum-zurueck", "bb-spalte", "bb-spalte-senden", "bb-spalte-zurueck"];
        await Berichtedatum.FocusAsync();
        var ringe = new List<Ringmessung>();
        for (var station = 0; station < soll.Length; station++)
        {
            if (station > 0)
            {
                await _seite.Keyboard.PressAsync("Tab");
            }

            await Assertions.Expect(_seite.Locator("#" + soll[station])).ToBeFocusedAsync();
            ringe.Add(await Feldkontrast.MissFokusringAsync());
        }

        var zuSchwach = ringe.Select((ring, nr) => (ring, nr)).Where(x => !(x.ring.Kontrast >= 4.5 && x.ring.Breite == 2 && Math.Abs(x.ring.Abstand) == 2 && x.ring.IstSichtbar && x.ring.Unterscheidbar)).ToArray();
        Assert.That(zuSchwach, Is.Empty, string.Join("; ", zuSchwach.Select(x => $"{soll[x.nr]}: {x.ring.Kontrast:0.00}:1, {x.ring.Breite} px, Abstand {x.ring.Abstand}")));
        await Berichtedatum.FocusAsync();
        await _seite.Keyboard.PressAsync("Shift+Tab");
        Assert.That(await _seite.EvaluateAsync<string>("() => document.activeElement.id"), Is.Not.EqualTo("bb-datum"), "Umschalt+Tab verlässt das Feld nach hinten");
    }

    // Speichern mit der Eingabetaste im Feld, ohne Maus.
    public async Task SpeichertDasBerichtsdatumPerEingabetasteAsync() => await Berichtedatum.PressAsync("Enter");

    // R00130 Kriterium 187, Kontrast: jeder sichtbare Text der Seite (samt Fehler- und Zukunftshinweis, sofern gezeigt) hält 4,5:1 in allen drei Themen bei 360 px.
    public async Task JederTextDerBerichteHaelt45ZuEinInAllenThemenBei360PixelAsync()
    {
        var befunde = new List<string>();
        var gefunden = new HashSet<string>();
        foreach (var thema in Enum.GetValues<Feldthema>())
        {
            await Feldkontrast.StelleDarstellungEinAsync(thema, 360);
            var knoten = await Feldkontrast.MissAlleTextknotenAsync();
            gefunden.UnionWith(knoten.Select(k => k.Text));
            befunde.AddRange(knoten.Where(k => k.Kontrast < 4.5).Select(k => $"{thema}: „{k.Text}“ ({k.Ort}) {k.Kontrast:0.00}:1"));
        }

        // Die Abtastung kürzt Texte auf 40 Zeichen, deshalb Anfänge.
        foreach (var anfang in new[] { "Eine Karte in dieser Spalte zählt a", "TT.MM.JJJJ · Der erste Tag zählt mi", "Gib ein gültiges Datum im Format TT", "Gilt für Burndown, Durchsatz und Fe" })
        {
            Assert.That(gefunden.Any(text => text.StartsWith(anfang, StringComparison.Ordinal)), Is.True, $"Positivkontrolle: die Abtastung hat „{anfang}“ der Berichte gefunden");
        }

        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    // Hält die nächste Speicherung von „Rechnen ab“ an, bis der Test sie freigibt; zählt die Anfragen, die den Server erreichen.
    public async Task<Anhaltesteuerung> HaeltDieSpeicherungDesDatumsAnAsync()
    {
        var steuerung = new Anhaltesteuerung();
        await _seite.RouteAsync("**/api/boards/*/rechnen-ab", async route =>
        {
            steuerung.Zaehle();
            await steuerung.WarteAsync();
            await route.ContinueAsync();
        });
        return steuerung;
    }

    public async Task DieSeiteSendetNochNichtsMehrAlsEinmalAsync(Anhaltesteuerung steuerung)
    {
        await Assertions.Expect(_seite.Locator("#bb-rechnen-formular")).ToHaveAttributeAsync("aria-busy", "true");
        await Assertions.Expect(_seite.Locator("#bb-erledigt-formular")).ToHaveAttributeAsync("aria-busy", "true");
        await _seite.Locator("#bb-datum-senden").ClickAsync(new() { Force = true });
        await Berichtedatum.PressAsync("Enter");
        await _seite.WaitForTimeoutAsync(300);
        Assert.That(steuerung.Anfragen, Is.EqualTo(1), "ein zweites Speichern sendet nichts");
        await Assertions.Expect(Berichtedatum).ToHaveValueAsync(steuerung.Eingabe);
    }

    // Netz nach Bedarf: Die Speicherungen erreichen den Server, ihre Antwort geht aber verloren (der Mensch weiß nicht, ob gespeichert ist); das Lesen des Stands fällt aus.
    public async Task<Netzstoerung> LegtDasNetzNachBedarfLahmAsync()
    {
        var stoerung = new Netzstoerung();
        foreach (var pfad in new[] { "rechnen-ab", "erledigt-heisst" })
        {
            await _seite.RouteAsync("**/api/boards/*/" + pfad, async route =>
            {
                if (!stoerung.SpeicherungOhneAntwort)
                {
                    await route.ContinueAsync();
                    return;
                }

                // Die Anfrage geht über einen eigenen Kontext mit den Cookies von jetzt zum Server (selbstsigniertes Zertifikat der Testinstanz); die Antwort wird verworfen.
                await using var anfragen = await _playwright.APIRequest.NewContextAsync(new() { IgnoreHTTPSErrors = true, StorageState = await _kontext.StorageStateAsync() });
                await anfragen.FetchAsync(route.Request.Url, new() { Method = route.Request.Method, Headers = route.Request.Headers.Where(zeile => !new[] { "host", "content-length", "cookie", "accept-encoding" }.Contains(zeile.Key, StringComparer.OrdinalIgnoreCase)), DataByte = route.Request.PostDataBuffer });
                await route.AbortAsync();
            });
        }

        await _seite.RouteAsync("**/api/boards/*/berichtsbasis", async route =>
        {
            if (stoerung.LesenFaelltAus && route.Request.Method == "GET")
            {
                stoerung.ZaehleLesefehler();
                await route.AbortAsync();
                return;
            }

            await route.ContinueAsync();
        });
        return stoerung;
    }

    public async Task LaedtDenNeuenStandAsync(Netzstoerung stoerung)
    {
        var vorher = stoerung.Lesefehler;
        await _seite.Locator("#bb-neuer-stand").ClickAsync();
        if (stoerung.LesenFaelltAus)
        {
            for (var versuch = 0; versuch < 50 && stoerung.Lesefehler == vorher; versuch++)
            {
                await _seite.WaitForTimeoutAsync(100);
            }

            Assert.That(stoerung.Lesefehler, Is.GreaterThan(vorher), "das Nachladen hat den Server versucht");
            await _seite.WaitForTimeoutAsync(300);
        }
    }

    public async Task SiehtDieWarnungKeineBestaetigungAsync(bool sichtbar)
    {
        if (sichtbar)
        {
            await Assertions.Expect(_seite.Locator("#bb-unbestaetigt")).ToBeVisibleAsync();
            await Assertions.Expect(_seite.Locator("#bb-unbestaetigt-text")).ToHaveTextAsync("Keine Bestätigung erhalten. Die Einstellung kann trotzdem gespeichert worden sein.");
        }
        else
        {
            await Assertions.Expect(_seite.Locator("#bb-unbestaetigt")).ToBeHiddenAsync();
        }
    }

    internal sealed class Netzstoerung
    {
        private int _lesefehler;

        public volatile bool SpeicherungOhneAntwort;

        public volatile bool LesenFaelltAus;

        public int Lesefehler => Volatile.Read(ref _lesefehler);

        public void ZaehleLesefehler() => Interlocked.Increment(ref _lesefehler);
    }

    internal sealed class Anhaltesteuerung
    {
        private readonly TaskCompletionSource _frei = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _anfragen;

        public int Anfragen => Volatile.Read(ref _anfragen);

        public string Eingabe { get; set; } = "";

        public void Zaehle() => Interlocked.Increment(ref _anfragen);

        public Task WarteAsync() => _frei.Task;

        public void Gib() => _frei.TrySetResult();
    }
}
