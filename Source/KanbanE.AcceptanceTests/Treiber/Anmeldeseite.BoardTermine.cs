using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Termine (R00129 F0094, Artboard D0008 #termine): Treiber der Seite — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private ILocator Terminzeilen => _seite.Locator("#bt-liste > li");

    public async Task OeffneTermineUeberDieAdresseAsync(string slug)
    {
        // R00129, US-3: „Vergangen“ bezieht sich auf den 12.12.2026 in Ortszeit des Browsers.
        await _seite.Clock.SetFixedTimeAsync(new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Local));
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/termine'; }}");
        await Assertions.Expect(_seite.Locator("#bt-inhalt")).ToBeVisibleAsync();
    }

    public async Task OeffneTermineUeberDieAdresseOhneRechtAsync(string slug) =>
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/termine'; }}");

    public async Task SiehtKeinRechtFuerDieTermineAsync()
    {
        await Assertions.Expect(_seite.Locator("#bt-ueberschrift")).ToHaveTextAsync("Kein Recht");
        await Assertions.Expect(_seite.Locator("#bt-sperrtext")).ToHaveTextAsync("Du hast kein Recht, die Termine dieses Boards einzurichten.");
        await Assertions.Expect(_seite.Locator("#bt-zum-board")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#bt-inhalt")).ToBeHiddenAsync();
        await Assertions.Expect(Terminzeilen).ToHaveCountAsync(0);
    }

    // Name, Datum (TT.MM.JJJJ) und der Zusatz „Vergangen“ je Zeile in der Folge der Liste.
    public async Task SiehtDieTermineAsync(params (string Name, string Datum, bool Vergangen)[] erwartet)
    {
        await Assertions.Expect(Terminzeilen).ToHaveCountAsync(erwartet.Length);
        await Assertions.Expect(Terminzeilen.Locator("[data-bt-name]")).ToHaveTextAsync(erwartet.Select(termin => termin.Name).ToArray());
        await Assertions.Expect(Terminzeilen.Locator("time")).ToHaveTextAsync(erwartet.Select(termin => termin.Datum).ToArray());
        await Assertions.Expect(Terminzeilen.Locator(".bt-vergangen")).ToHaveCountAsync(erwartet.Count(termin => termin.Vergangen));
        await Assertions.Expect(_seite.Locator("#bt-anzahl")).ToHaveTextAsync($"({erwartet.Length})");
    }

    public async Task SiehtDenLeerzustandAsync() => await Assertions.Expect(_seite.Locator("#bt-leer")).ToHaveTextAsync("Noch keine Termine.");

    public async Task OeffnetDasFormularZumAnlegenAsync()
    {
        await _seite.Locator("#bt-anlegen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bt-formulartitel")).ToHaveTextAsync("Termin anlegen");
        await Assertions.Expect(_seite.Locator("#bt-name")).ToBeFocusedAsync();
    }

    public async Task FuelltDasTerminformularAsync(string name, string datum, string farbe, string linie, string staerke)
    {
        await _seite.Locator("#bt-name").FillAsync(name);
        await _seite.Locator("#bt-datum").FillAsync(datum);
        await _seite.Locator($"#bt-formular input[name='bt-farbe'][value='{farbe}']").CheckAsync();
        await _seite.Locator($"#bt-formular input[name='bt-linie'][value='{linie}']").CheckAsync();
        await _seite.Locator($"#bt-formular input[name='bt-staerke'][value='{staerke}']").CheckAsync();
    }

    public async Task SendetDasTerminformularAsync() => await _seite.Locator("#bt-senden").ClickAsync();

    public async Task SiehtDieLinienprobeAsync(string art, string breite)
    {
        var vorschau = _seite.Locator("#bt-vorschau");
        await Assertions.Expect(vorschau).ToHaveCSSAsync("border-top-style", art);
        await Assertions.Expect(vorschau).ToHaveCSSAsync("border-top-width", breite);
    }

    public async Task SiehtDenFeldfehlerAsync(string feld, string text)
    {
        await Assertions.Expect(_seite.Locator($"#bt-{feld}-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(_seite.Locator($"#bt-{feld}")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator($"#bt-{feld}")).ToHaveAttributeAsync("aria-invalid", "true");
    }

    public async Task KlicktAendernAsync(string name) => await ZeileVon(name).Locator("[data-aktion='aendern']").ClickAsync();

    public async Task KlicktEntfernenAsync(string name) => await ZeileVon(name).Locator("[data-aktion='entfernen']").ClickAsync();

    public async Task SiehtDieEntfernenRueckfrageAsync(string name, string datum)
    {
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage-titel")).ToHaveTextAsync($"Termin „{name}“ vom {datum} entfernen?");
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage-abbrechen")).ToBeFocusedAsync();
    }

    public async Task BrichtDieEntfernenRueckfrageAbAsync(string name)
    {
        await _seite.Locator("#bt-rueckfrage-abbrechen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage")).ToBeHiddenAsync();
        await Assertions.Expect(ZeileVon(name).Locator("[data-aktion='entfernen']")).ToBeFocusedAsync();
    }

    public async Task BestaetigtDasEntfernenDesTerminsAsync() => await _seite.Locator("#bt-rueckfrage-senden").ClickAsync();

    // Befund Muss (79, Datenverlust): die Rückfrage gilt dem Stand, den der Mensch sah. Ändert eine andere Sitzung den Termin, schließt die Seite die Rückfrage und sagt es; entfernt wird nichts.
    public async Task SiehtDieGeschlosseneRueckfrageMitHinweisAufDenGeaendertenTerminAsync()
    {
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#bt-meldung")).ToHaveTextAsync("Der Termin wurde inzwischen geändert. Er wurde nicht entfernt. Prüfe den neuen Stand und entferne ihn bei Bedarf erneut.");
        await Assertions.Expect(_seite.Locator("#bt-meldung")).ToBeFocusedAsync();
    }

    // Hält die Lesungen der Liste an (der Weckruf kommt an, die Antwort der Liste noch nicht): die Seite zeigt noch den alten Stand, die Rückfrage bleibt offen.
    public async Task<Terminanhaltung> HaeltDieLesungDerTermineAnAsync()
    {
        var anhaltung = new Terminanhaltung();
        await _seite.RouteAsync("**/api/boards/*/termine", async route =>
        {
            if (route.Request.Method == "GET")
            {
                await anhaltung.Zaehle();
            }

            await route.ContinueAsync();
        });
        return anhaltung;
    }

    public async Task WartetAufDieAngehalteneLesungAsync(Terminanhaltung anhaltung)
    {
        for (var versuch = 0; versuch < 200 && anhaltung.Anfragen == 0; versuch++)
        {
            await _seite.WaitForTimeoutAsync(50);
        }

        Assert.That(anhaltung.Anfragen, Is.GreaterThan(0), "der Weckruf hat die Lesung der Liste ausgelöst");
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage")).ToBeVisibleAsync();
    }

    public async Task SiehtDenHinweisDassDerTerminNichtEntferntWurdeAsync()
    {
        await Assertions.Expect(_seite.Locator("#bt-rueckfrage")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#bt-meldung")).ToHaveTextAsync("Der Termin wurde inzwischen geändert. Er wurde nicht entfernt. Prüfe den neuen Stand und entferne ihn bei Bedarf erneut.");
    }

    public async Task SiehtDenVeraltetHinweisMitNeuemStandAsync()
    {
        await Assertions.Expect(_seite.Locator("#bt-formularfehler")).ToContainTextAsync("Der Termin wurde inzwischen geändert.");
        await Assertions.Expect(_seite.Locator("#bt-neuer-stand-laden")).ToBeFocusedAsync();
    }

    public async Task LaedtDenNeuenStandAsync(string datumImFormular)
    {
        await _seite.Locator("#bt-neuer-stand-laden").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bt-datum")).ToHaveValueAsync(datumImFormular);
    }

    public async Task SiehtDieSeiteInDerBreiteAsync() =>
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"), Is.True, "kein Überlauf nach rechts");

    public async Task SiehtKeinEingefuegtesElementAusDemNamenAsync() =>
        Assert.That(await _seite.EvaluateAsync<int>("() => document.querySelectorAll('#bt-liste b, #bt-liste img').length"), Is.Zero);

    // R00129 F0094, 144 Kombinationen: jede Wahl aus Farbe × Linie × Stärke zeigt die Vorschau; jede hat eine eigene Darstellung (Strichart, Breite, Farbton — hell und dunkel),
    // und ohne Farbe unterscheiden sich die Linienarten (Strichart) und Stärken (Breite). Gemessen am echten Stil der Vorschau, bedient über die Auswahlfelder.
    public async Task ZeigtJedeKombinationAusFarbeLinieUndStaerkeEineEigeneDarstellungAsync()
    {
        var farben = await WerteDerWahlAsync("farbe");
        var linien = await WerteDerWahlAsync("linie");
        var staerken = await WerteDerWahlAsync("staerke");
        Assert.That((farben.Length, linien.Length, staerken.Length), Is.EqualTo((16, 3, 3)), "16 Farben × 3 Linien × 3 Stärken");

        var hell = new Dictionary<string, string>();
        var dunkel = new Dictionary<string, string>();
        var ohneFarbe = new Dictionary<(string Linie, string Staerke), string>();
        var doppelt = new List<string>();
        var gesehen = 0;
        foreach (var farbe in farben)
        {
            await _seite.Locator($"#bt-formular input[name='bt-farbe'][value='{farbe}']").CheckAsync();
            foreach (var linie in linien)
            {
                await _seite.Locator($"#bt-formular input[name='bt-linie'][value='{linie}']").CheckAsync();
                foreach (var staerke in staerken)
                {
                    await _seite.Locator($"#bt-formular input[name='bt-staerke'][value='{staerke}']").CheckAsync();
                    var kombination = $"{farbe}/{linie}/{staerke}";
                    var stil = await _seite.EvaluateAsync<string[]>("""
                        () => {
                          const lies = () => { const s = getComputedStyle(document.getElementById('bt-vorschau')); return [s.borderTopStyle, s.borderTopWidth, s.borderTopColor]; };
                          const [artHell, breiteHell, tonHell] = lies();
                          const vorher = document.documentElement.dataset.theme;
                          document.documentElement.dataset.theme = 'dark';
                          const [, , tonDunkel] = lies();
                          if (vorher === undefined) delete document.documentElement.dataset.theme; else document.documentElement.dataset.theme = vorher;
                          return [artHell, breiteHell, tonHell, tonDunkel];
                        }
                        """);
                    var ohneTon = stil[0] + " " + stil[1];
                    if (!hell.TryAdd(ohneTon + " " + stil[2], kombination))
                    {
                        doppelt.Add($"hell: {kombination} wie {hell[ohneTon + " " + stil[2]]}");
                    }

                    if (!dunkel.TryAdd(ohneTon + " " + stil[3], kombination))
                    {
                        doppelt.Add($"dunkel: {kombination} wie {dunkel[ohneTon + " " + stil[3]]}");
                    }

                    if (ohneFarbe.TryGetValue((linie, staerke), out var bisher))
                    {
                        Assert.That(ohneTon, Is.EqualTo(bisher), $"{kombination}: Strichart und Breite hängen nicht von der Farbe ab");
                    }
                    else
                    {
                        ohneFarbe[(linie, staerke)] = ohneTon;
                    }

                    gesehen++;
                }
            }
        }

        Assert.That(gesehen, Is.EqualTo(144));
        Assert.That(doppelt, Is.Empty, "jede Kombination hat ihre eigene Darstellung: " + string.Join("; ", doppelt));
        Assert.That(ohneFarbe.Values.Distinct().Count(), Is.EqualTo(9), "ohne Farbe unterscheiden sich alle 9 Paare aus Linie und Stärke");
        Assert.That(linien.Select(linie => ohneFarbe[(linie, staerken[0])].Split(' ')[0]).Distinct().Count(), Is.EqualTo(3), "die drei Linienarten haben verschiedene Striche");
        Assert.That(staerken.Select(staerke => ohneFarbe[(linien[0], staerke)].Split(' ')[1]).Distinct().Count(), Is.EqualTo(3), "die drei Stärken haben verschiedene Breiten");
    }

    private async Task<string[]> WerteDerWahlAsync(string gruppe) =>
        await _seite.EvaluateAsync<string[]>($"() => Array.from(document.querySelectorAll(\"#bt-formular input[name='bt-{gruppe}']\")).map(radio => radio.value)");

    // R00129 F0094, Grenze: bei 20 Terminen entfällt „Termin anlegen“, der Hinweis nennt die Grenze (Wortlaut des freigegebenen Artboards D0008 #termine-voll).
    public async Task SiehtDenHinweisAufDieGrenzeStattDesAnlegensAsync(int anzahl)
    {
        await Assertions.Expect(Terminzeilen).ToHaveCountAsync(anzahl);
        await Assertions.Expect(_seite.Locator("#bt-anzahl")).ToHaveTextAsync($"({anzahl})");
        await Assertions.Expect(_seite.Locator("#bt-anlegen")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#bt-grenze")).ToHaveTextAsync("Pro Board sind höchstens 20 Termine möglich.");
        await Assertions.Expect(_seite.Locator("#bt-grenze")).ToHaveAttributeAsync("role", "status");
    }

    public async Task SiehtDasAnlegenWiederAngebotenAsync(int anzahl)
    {
        await Assertions.Expect(Terminzeilen).ToHaveCountAsync(anzahl);
        await Assertions.Expect(_seite.Locator("#bt-anlegen")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#bt-grenze")).ToBeHiddenAsync();
    }

    // Ein anderer Administrator hat den 20. gesetzt, während das Formular offen war: die Seite sagt es nach dem Speichern, zeigt den neuen Stand und legt nichts an.
    public async Task SiehtDieMeldungUeberDenInzwischenVollenStandAsync()
    {
        await Assertions.Expect(_seite.Locator("#bt-meldung")).ToHaveTextAsync("Termin nicht angelegt. Das Board hat inzwischen 20 Termine.");
        await Assertions.Expect(_seite.Locator("#bt-meldung")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#bt-formular")).ToBeHiddenAsync();
    }

    // R00129 F0094, Senden: hält das Speichern (Anlegen und Ändern) am Netz an, bis der Test es freigibt, und zählt die schreibenden Anfragen, die den Server erreichen.
    public async Task<Terminanhaltung> HaeltDasSpeichernDerTermineAnAsync()
    {
        var anhaltung = new Terminanhaltung();
        await _seite.RouteAsync("**/api/boards/*/termine**", async route =>
        {
            if (route.Request.Method == "GET")
            {
                await route.ContinueAsync();
                return;
            }

            var frei = anhaltung.Zaehle();
            await frei;
            await route.ContinueAsync();
        });
        return anhaltung;
    }

    public async Task SpeichertDasTerminformularMitDerEingabetasteAsync() => await _seite.Locator("#bt-name").PressAsync("Enter");

    // Doppelklick, Eingabetaste im Feld (zweimal) und noch ein Klick während die Antwort aussteht: nichts davon sendet ein zweites Mal, die Liste bleibt, die Eingabe bleibt sichtbar.
    public async Task DieSeiteSendetBisZurAntwortKeinZweitesMalAsync(Terminanhaltung anhaltung, int zeilenVorher, string name)
    {
        await Assertions.Expect(_seite.Locator("#bt-formular")).ToHaveAttributeAsync("aria-busy", "true");
        await Assertions.Expect(_seite.Locator("#bt-senden")).ToHaveAttributeAsync("aria-disabled", "true");
        await _seite.Locator("#bt-senden").ClickAsync(new() { ClickCount = 2, Force = true });
        await _seite.Locator("#bt-name").PressAsync("Enter");
        await _seite.Locator("#bt-datum").PressAsync("Enter");
        await _seite.Locator("#bt-senden").ClickAsync(new() { Force = true });
        await _seite.WaitForTimeoutAsync(400);
        Assert.That(anhaltung.Anfragen, Is.EqualTo(1), "die erste Anfrage hat den Server erreicht, ein zweites Speichern sendet nichts");
        await Assertions.Expect(Terminzeilen).ToHaveCountAsync(zeilenVorher);
        await Assertions.Expect(_seite.Locator("#bt-name")).ToHaveValueAsync(name);
        await Assertions.Expect(_seite.Locator("#bt-formular")).ToBeVisibleAsync();
    }

    public async Task WartetAufDieErsteAnfrageAsync(Terminanhaltung anhaltung)
    {
        for (var versuch = 0; versuch < 100 && anhaltung.Anfragen == 0; versuch++)
        {
            await _seite.WaitForTimeoutAsync(50);
        }

        Assert.That(anhaltung.Anfragen, Is.EqualTo(1), "die erste Anfrage erreicht den Server");
    }

    // R00129 F0094, Tastatur: mit Tab von „Name“ bis „Speichern“, jede Station liegt ganz im Fenster (kein waagrechtes Scrollen) und trägt einen sichtbaren Ring mit 4,5:1.
    public async Task DieTastaturFuehrtDurchDasTerminformularMitSichtbaremFokusAsync()
    {
        string[] soll = ["#bt-name", "#bt-datum", "#bt-formular input[name='bt-farbe']:checked", "#bt-formular input[name='bt-linie']:checked", "#bt-formular input[name='bt-staerke']:checked", "#bt-abbrechen", "#bt-senden"];
        await _seite.Locator("#bt-name").FocusAsync();
        var ringe = new List<Ringmessung>();
        var ausserhalb = new List<string>();
        for (var station = 0; station < soll.Length; station++)
        {
            if (station > 0)
            {
                await _seite.Keyboard.PressAsync("Tab");
            }

            await Assertions.Expect(_seite.Locator(soll[station])).ToBeFocusedAsync();
            ringe.Add(await Feldkontrast.MissFokusringAsync());
            if (!await _seite.EvaluateAsync<bool>("() => { const r = document.activeElement.getBoundingClientRect(); return r.left >= 0 && r.right <= document.documentElement.clientWidth; }"))
            {
                ausserhalb.Add(soll[station]);
            }
        }

        var zuSchwach = ringe.Select((ring, nr) => (ring, nr)).Where(x => !(x.ring.Kontrast >= 4.5 && x.ring.Breite == 2 && Math.Abs(x.ring.Abstand) == 2 && x.ring.IstSichtbar && x.ring.Unterscheidbar)).ToArray();
        Assert.That(zuSchwach, Is.Empty, string.Join("; ", zuSchwach.Select(x => $"{soll[x.nr]}: {x.ring.Kontrast:0.00}:1, {x.ring.Breite} px, Abstand {x.ring.Abstand}, sichtbar {x.ring.IstSichtbar}")));
        Assert.That(ausserhalb, Is.Empty, "jede Station liegt ohne waagrechtes Scrollen im Fenster");
    }

    // Auswahl und Eingabe nur mit Tasten: Pfeil rechts wählt die nächste Farbe und die Vorschau folgt; Name und Datum tippt man; die Eingabetaste speichert.
    public async Task BedientDasFormularNurMitTastenAsync(string name, string datum)
    {
        await _seite.Locator("#bt-name").FocusAsync();
        await _seite.Keyboard.TypeAsync(name);
        await _seite.Keyboard.PressAsync("Tab");
        await _seite.Keyboard.TypeAsync(datum);
        await _seite.Keyboard.PressAsync("Tab");
        var vorher = await _seite.EvaluateAsync<string>("() => getComputedStyle(document.getElementById('bt-vorschau')).borderTopColor");
        await _seite.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(_seite.Locator("#bt-formular input[name='bt-farbe']:checked")).ToHaveAttributeAsync("value", "rose");
        Assert.That(await _seite.EvaluateAsync<string>("() => getComputedStyle(document.getElementById('bt-vorschau')).borderTopColor"), Is.Not.EqualTo(vorher), "die Vorschau folgt der Tastenwahl");
        await _seite.Locator("#bt-datum").FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
    }

    public async Task OeffnetDasFormularZumAnlegenMitDerTastaturAsync()
    {
        await _seite.Locator("#bt-anlegen").FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(_seite.Locator("#bt-formulartitel")).ToHaveTextAsync("Termin anlegen");
        await Assertions.Expect(_seite.Locator("#bt-name")).ToBeFocusedAsync();
    }

    // Von „Termin anlegen“ führt Tab in die Zeilen: je Zeile „Ändern“, dann „Entfernen“, beide mit sichtbarem Ring.
    public async Task DieTastaturFuehrtDurchDieZeilenMitSichtbaremFokusAsync()
    {
        await _seite.Locator("#bt-anlegen").FocusAsync();
        var ringe = new List<Ringmessung>();
        foreach (var aktion in new[] { "aendern", "entfernen" })
        {
            await _seite.Keyboard.PressAsync("Tab");
            await Assertions.Expect(Terminzeilen.First.Locator($"[data-aktion='{aktion}']")).ToBeFocusedAsync();
            ringe.Add(await Feldkontrast.MissFokusringAsync());
        }

        var zuSchwach = ringe.Where(ring => !(ring.Kontrast >= 4.5 && ring.IstSichtbar && ring.Unterscheidbar)).ToArray();
        Assert.That(zuSchwach, Is.Empty, string.Join("; ", zuSchwach.Select(ring => $"{ring.Name}: {ring.Kontrast:0.00}:1")));
    }

    // R00129 F0094, Kontrast: jeder sichtbare Text der Seite hält 4,5:1 in allen drei Themen bei 360 px; die Positivkontrolle nennt die Anfänge der erwarteten Texte.
    public async Task JederTextDerTermineHaelt45ZuEinInAllenThemenBei360PixelAsync(params string[] erwarteteAnfaenge)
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

        foreach (var anfang in erwarteteAnfaenge)
        {
            Assert.That(gefunden.Any(text => text.StartsWith(anfang, StringComparison.Ordinal)), Is.True, $"Positivkontrolle: die Abtastung hat „{anfang}“ gefunden");
        }

        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    public async Task BrichtDasFormularMitDerAbbrechenTasteAbAsync() => await _seite.Locator("#bt-abbrechen").ClickAsync();

    internal sealed class Terminanhaltung
    {
        private TaskCompletionSource _frei = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _anfragen;

        public int Anfragen => Volatile.Read(ref _anfragen);

        public Task Zaehle()
        {
            Interlocked.Increment(ref _anfragen);
            return _frei.Task;
        }

        public void Gib() => _frei.TrySetResult();

        // Für die nächste Speicherung: Zähler auf null, Schranke wieder zu.
        public void HalteNeu()
        {
            Interlocked.Exchange(ref _anfragen, 0);
            _frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    private ILocator ZeileVon(string name) => Terminzeilen.Filter(new() { Has = _seite.Locator("[data-bt-name]", new() { HasTextString = name }) });
}
