using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Berichte · Fever-Chart (R00131 F0098, Artboard D0008 #fever): Treiber des Abschnitts — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private static readonly ImmutableArray<string> FeverFelder = ["puffer", "perzentil", "wochentage", "gelb-von", "gelb-bis", "rot-von", "rot-bis", "aufloesung", "zieltermin"];

    private ILocator Feverfeld(string name) => _seite.Locator("#bf-" + name);

    public async Task SiehtDenFeverabschnittAsync() => await Assertions.Expect(_seite.Locator("#bf-felder")).ToBeVisibleAsync();

    public async Task SiehtKeinenFeverabschnittAsync() => await Assertions.Expect(_seite.Locator("#bf-formular")).ToBeHiddenAsync();

    // Die Werte der neun Felder als Text „puffer|perzentil|wochentage|gelbVon-gelbBis|rotVon-rotBis|aufloesung|zieltermin“ (Auswahl als Wert, leer als -).
    public async Task SiehtDenFeverstandAsync(string erwartet)
    {
        await Assertions.Expect(_seite.Locator("#bf-felder")).ToBeVisibleAsync();
        string gelesen = "";
        for (var versuch = 0; versuch < 50; versuch++)
        {
            gelesen = await LiesFeverstandAsync();
            if (gelesen == erwartet)
            {
                return;
            }

            await _seite.WaitForTimeoutAsync(100);
        }

        Assert.That(gelesen, Is.EqualTo(erwartet));
    }

    private async Task<string> LiesFeverstandAsync()
    {
        var werte = new List<string>();
        foreach (var name in FeverFelder)
        {
            var wert = await Feverfeld(name).InputValueAsync();
            werte.Add(wert == "" ? "-" : wert);
        }

        return $"{werte[0]}|{werte[1]}|{werte[2]}|{werte[3]}-{werte[4]}|{werte[5]}-{werte[6]}|{werte[7]}|{werte[8]}";
    }

    public async Task GibtFeverEinAsync(string feld, string text)
    {
        if (feld is "perzentil" or "wochentage" or "aufloesung")
        {
            await Feverfeld(feld).SelectOptionAsync(new SelectOptionValue { Value = text });
            return;
        }

        await Feverfeld(feld).FillAsync(text);
    }

    public async Task SpeichertFeverAsync() => await Feverfeld("senden").ClickAsync();

    public async Task SetztFeverfeldZurueckAsync(string feld) => await Feverfeld(feld + "-zurueck").ClickAsync();

    public async Task SiehtDieFeverVorgabeAsync(string feld, string text) => await Assertions.Expect(Feverfeld(feld + "-vorgabe")).ToHaveTextAsync(text);

    public async Task SiehtDieFeverAufloesungsoptionenAsync(params string[] texte) => await Assertions.Expect(Feverfeld("aufloesung").Locator("option")).ToHaveTextAsync(texte);

    public async Task SiehtDieFeverEinheitAsync(string text) => await Assertions.Expect(Feverfeld("puffer-einheit")).ToHaveTextAsync(text);

    public async Task SiehtDenFeverfehlerAsync(string feld, string text, string fokus)
    {
        await Assertions.Expect(Feverfeld(feld + "-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(Feverfeld(fokus)).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Feverfeld(fokus)).ToBeFocusedAsync();
    }

    public async Task SiehtDenFeverhinweisAsync(string text) => await Assertions.Expect(Feverfeld("zieltermin-hinweis")).ToHaveTextAsync(text);

    public async Task FeverSpeichernIstGesperrtAsync(bool gesperrt)
    {
        if (gesperrt)
        {
            await Assertions.Expect(Feverfeld("senden")).ToHaveAttributeAsync("aria-disabled", "true");
        }
        else
        {
            await Assertions.Expect(Feverfeld("senden")).Not.ToHaveAttributeAsync("aria-disabled", "true");
        }
    }

    public async Task FeverZuruecksetzenIstGesperrtAsync(string feld, bool gesperrt)
    {
        if (gesperrt)
        {
            await Assertions.Expect(Feverfeld(feld + "-zurueck")).ToHaveAttributeAsync("aria-disabled", "true");
        }
        else
        {
            await Assertions.Expect(Feverfeld(feld + "-zurueck")).Not.ToHaveAttributeAsync("aria-disabled", "true");
        }
    }

    // Die erste Lesung des Fever-Stands ist unterwegs und holt den Stand des Servers von jetzt; die Seite sieht ihn erst nach der Freigabe.
    public async Task WartetBisDasErsteFeverLesenUnterwegsIstAsync(Feversteuerung steuerung) => await steuerung.ErstesLesenGeholt.WaitAsync(TimeSpan.FromSeconds(15));

    // Kommt ein zweites Lesen an den Server, hat die Seite auf den Weckruf reagiert; es kommt keines, wenn der Weckruf während der ersten Lesung verloren geht (dann nach drei Sekunden falsch).
    public async Task<bool> SiehtEinZweitesFeverLesenAsync(Feversteuerung steuerung)
    {
        for (var versuch = 0; versuch < 30 && steuerung.Lesungen < 2; versuch++)
        {
            await _seite.WaitForTimeoutAsync(100);
        }

        return steuerung.Lesungen >= 2;
    }

    public async Task SiehtDieAktualisierungsmeldungAsync() => await Assertions.Expect(_seite.Locator("#bb-status")).ToHaveTextAsync("Einstellungen aktualisiert.");

    // Zeichnet jede Änderung an den Fever-Einstellungen auf, die den Server erreicht, mit ihrem Körper; antwortet auf Wunsch erst, wenn der Test freigibt, oder gar nicht (die Antwort geht verloren).
    public async Task<Feversteuerung> BeobachtetDieFeverAenderungenAsync()
    {
        var steuerung = new Feversteuerung();
        await _seite.RouteAsync("**/api/boards/*/fever", async route =>
        {
            if (route.Request.Method != "PATCH")
            {
                steuerung.ZaehleLesung();
                if (steuerung.LesenFaelltAus)
                {
                    steuerung.ZaehleLesefehler();
                    await route.AbortAsync();
                    return;
                }

                if (steuerung.NimmtDasErsteLesenAus())
                {
                    // Der Server antwortet jetzt, die Seite bekommt die Antwort erst, wenn der Test sie freigibt: ein Stand, der beim Eintreffen schon überholt sein kann.
                    await using var anfragen = await _playwright.APIRequest.NewContextAsync(new() { IgnoreHTTPSErrors = true, StorageState = await _kontext.StorageStateAsync() });
                    var antwort = await anfragen.FetchAsync(route.Request.Url, new() { Method = "GET", Headers = new Dictionary<string, string> { ["Accept"] = "application/json" } });
                    steuerung.MeldeDasErsteLesenGeholt();
                    await steuerung.WarteAufDieFreigabeDesErstenLesensAsync();
                    await route.FulfillAsync(new() { Response = antwort });
                    return;
                }

                await route.ContinueAsync();
                return;
            }

            steuerung.Koerper.Enqueue(route.Request.PostData ?? "");
            if (steuerung.Anhalten)
            {
                await steuerung.WarteAsync();
            }

            if (steuerung.AntwortVerloren)
            {
                await using var anfragen = await _playwright.APIRequest.NewContextAsync(new() { IgnoreHTTPSErrors = true, StorageState = await _kontext.StorageStateAsync() });
                await anfragen.FetchAsync(route.Request.Url, new()
                {
                    Method = route.Request.Method,
                    Headers = route.Request.Headers.Where(zeile => !new[] { "host", "content-length", "cookie", "accept-encoding" }.Contains(zeile.Key, StringComparer.OrdinalIgnoreCase)).ToDictionary(zeile => zeile.Key, zeile => zeile.Value),
                    Data = route.Request.PostData
                });
                await route.AbortAsync();
                return;
            }

            await route.ContinueAsync();
        });
        return steuerung;
    }

    public async Task DieFeverSeiteSendetNochNichtsMehrAlsEinmalAsync(Feversteuerung steuerung)
    {
        await Assertions.Expect(_seite.Locator("#bf-formular")).ToHaveAttributeAsync("aria-busy", "true");
        await Feverfeld("senden").ClickAsync(new() { Force = true });
        await Feverfeld("puffer").PressAsync("Enter");
        await _seite.WaitForTimeoutAsync(300);
        Assert.That(steuerung.Koerper, Has.Count.EqualTo(1), "ein zweites Speichern sendet nichts");
    }

    public async Task SiehtDieFeverWarnungKeineBestaetigungAsync(bool sichtbar)
    {
        if (sichtbar)
        {
            await Assertions.Expect(_seite.Locator("#bb-unbestaetigt")).ToBeVisibleAsync();
        }
        else
        {
            await Assertions.Expect(_seite.Locator("#bb-unbestaetigt")).ToBeHiddenAsync();
        }
    }

    public async Task LaedtDenNeuenStandNachFeverAsync(Feversteuerung steuerung)
    {
        var vorher = steuerung.Lesefehler;
        await _seite.Locator("#bb-neuer-stand").ClickAsync();
        if (steuerung.LesenFaelltAus)
        {
            for (var versuch = 0; versuch < 50 && steuerung.Lesefehler == vorher; versuch++)
            {
                await _seite.WaitForTimeoutAsync(100);
            }

            Assert.That(steuerung.Lesefehler, Is.GreaterThan(vorher), "das Nachladen hat den Server versucht");
            await _seite.WaitForTimeoutAsync(300);
        }
    }

    // Tastatur: Tab folgt der Feldfolge — je Feld Eingabe, dann Zurücksetzen, zuletzt „Speichern“; jede Station trägt einen sichtbaren Fokusring (mindestens 4,5:1, 2 px, 2 px Abstand).
    public async Task DieTastaturFuehrtDurchDenFeverabschnittMitSichtbaremFokusAsync()
    {
        string[] soll = ["bf-puffer", "bf-puffer-zurueck", "bf-perzentil", "bf-perzentil-zurueck", "bf-wochentage", "bf-wochentage-zurueck", "bf-gelb-von", "bf-gelb-bis", "bf-gelb-zurueck", "bf-rot-von", "bf-rot-bis",
            "bf-rot-zurueck", "bf-aufloesung", "bf-aufloesung-zurueck", "bf-zieltermin", "bf-zieltermin-zurueck", "bf-senden"];
        await Feverfeld("puffer").FocusAsync();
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
    }

    public async Task SpeichertFeverPerEingabetasteAsync() => await Feverfeld("puffer").PressAsync("Enter");

    // Jeder sichtbare Text des Abschnitts (samt Fehler und Hinweis, sofern gezeigt) hält 4,5:1 in allen drei Themen bei 360 px.
    public async Task JederTextDesFeverabschnittsHaelt45ZuEinInAllenThemenBei360PixelAsync()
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

        foreach (var anfang in new[] { "Vorgabe aktiv: 95", "Vorgabe aktiv: kein Puffer", "Gib eine ganze Zahl von 1 bis 3650", "Der Zieltermin liegt vor dem Beginn" })
        {
            Assert.That(gefunden.Any(text => text.StartsWith(anfang, StringComparison.Ordinal)), Is.True, $"Positivkontrolle: die Abtastung hat „{anfang}“ gefunden");
        }

        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    public async Task DerFeverabschnittHatKeinWaagrechtesScrollenAsync()
    {
        var breiter = await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(breiter, Is.False, "kein waagrechtes Scrollen auf der Seite „Berichte“");
    }

    internal sealed class Feversteuerung
    {
        private readonly TaskCompletionSource _frei = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _geholt = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _erstesLesenFrei = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _lesefehler;
        private int _lesungen;
        private int _ersteLesungVergeben;

        public ConcurrentQueue<string> Koerper { get; } = new();

        public volatile bool Anhalten;

        public volatile bool AntwortVerloren;

        public volatile bool LesenFaelltAus;

        public volatile bool ErstesLesenAnhalten;

        public Task ErstesLesenGeholt => _geholt.Task;

        public int Lesungen => Volatile.Read(ref _lesungen);

        public void ZaehleLesung() => Interlocked.Increment(ref _lesungen);

        public bool NimmtDasErsteLesenAus() => ErstesLesenAnhalten && Interlocked.Exchange(ref _ersteLesungVergeben, 1) == 0;

        public void MeldeDasErsteLesenGeholt() => _geholt.TrySetResult();

        public Task WarteAufDieFreigabeDesErstenLesensAsync() => _erstesLesenFrei.Task;

        public void GibDasErsteLesenFrei() => _erstesLesenFrei.TrySetResult();

        public int Lesefehler => Volatile.Read(ref _lesefehler);

        public void ZaehleLesefehler() => Interlocked.Increment(ref _lesefehler);

        public Task WarteAsync() => _frei.Task;

        public void Gib() => _frei.TrySetResult();
    }
}
