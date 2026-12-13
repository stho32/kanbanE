using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Anwendungen (R00132 F0091, Artboards D0008 #anwendungen, D0007 #kopf-anwendungen, D0004 #anwendungen-gebunden): Treiber der Seite — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private ILocator Anwendungshaken => _seite.Locator("#ba-liste input[type=checkbox]");

    public async Task OeffneAnwendungenUeberDieAdresseAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/anwendungen'; }}");
        await Assertions.Expect(_seite.Locator("#ba-inhalt")).ToBeVisibleAsync();
    }

    public async Task OeffneDieBoardsichtAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}'; }}");
        await Assertions.Expect(_seite.Locator("#board-titelzeile")).ToBeVisibleAsync();
    }

    public async Task OeffneAnwendungenUeberDieAdresseOhneRechtAsync(string slug) =>
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/anwendungen'; }}");

    public async Task SiehtKeinRechtFuerDieAnwendungenAsync()
    {
        await Assertions.Expect(_seite.Locator("#ba-ueberschrift")).ToHaveTextAsync("Kein Recht");
        await Assertions.Expect(_seite.Locator("#ba-sperrtext")).ToHaveTextAsync("Du darfst die Anwendungen dieses Boards nicht ändern.");
        await Assertions.Expect(_seite.Locator("#ba-ueberschrift")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#ba-zum-board")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#ba-inhalt")).ToBeHiddenAsync();
    }

    // Kürzel, Name und Haken je Zeile in der Folge der Liste.
    public async Task SiehtDieAnwendungenAsync(params (string Kuerzel, string Name, bool Gebunden)[] erwartet)
    {
        var zeilen = _seite.Locator("#ba-liste > label");
        await Assertions.Expect(zeilen).ToHaveCountAsync(erwartet.Length);
        await Assertions.Expect(zeilen.Locator("code")).ToHaveTextAsync(erwartet.Select(eintrag => eintrag.Kuerzel).ToArray());
        await Assertions.Expect(zeilen.Locator("bdi")).ToHaveTextAsync(erwartet.Select(eintrag => eintrag.Name).ToArray());
        for (var nr = 0; nr < erwartet.Length; nr++)
        {
            await Assertions.Expect(Anwendungshaken.Nth(nr)).ToBeCheckedAsync(new() { Checked = erwartet[nr].Gebunden });
        }

        await Assertions.Expect(_seite.Locator("#ba-liste")).ToHaveAttributeAsync("aria-label", "Anwendungen");
        await Assertions.Expect(_seite.Locator("#ba-einleitung")).ToHaveTextAsync("Kreuze die Anwendungen an, die du an dieses Board binden möchtest. Entferne den Haken, um eine Bindung zu lösen.");
    }

    public async Task SiehtDenLeerzustandDerAnwendungenAsync()
    {
        await Assertions.Expect(_seite.Locator("#ba-leer")).ToHaveTextAsync("Es sind keine Anwendungen eingetragen. Das Register pflegt der Superadmin.");
        await Assertions.Expect(_seite.Locator("#ba-liste > label")).ToHaveCountAsync(0);
    }

    // Die Anwendung verschwindet aus dem Register, während die Seite sie noch zeigt: die Zeile bleibt, bis der Mensch sie anrührt.
    public async Task SiehtDieZeileAsync(string kuerzel) => await Assertions.Expect(_seite.Locator($"#ba-liste input[value='{kuerzel}']")).ToHaveCountAsync(1);

    public async Task SiehtKeineZeileAsync(string kuerzel) => await Assertions.Expect(_seite.Locator($"#ba-liste input[value='{kuerzel}']")).ToHaveCountAsync(0);

    public async Task SetztDenHakenNurAsync(string kuerzel, bool gesetzt) => await _seite.Locator($"#ba-liste input[value='{kuerzel}']").SetCheckedAsync(gesetzt);

    public async Task SetztDenHakenAsync(string kuerzel, bool gesetzt)
    {
        var haken = _seite.Locator($"#ba-liste input[value='{kuerzel}']");
        // Der Haken sendet sofort: erst nach der Antwort des Servers ist der Stand bestätigt.
        await _seite.RunAndWaitForResponseAsync(() => haken.SetCheckedAsync(gesetzt), antwort => antwort.Url.Contains("/anwendungen/" + kuerzel, StringComparison.Ordinal));
        await Assertions.Expect(_seite.Locator("#ba-liste")).ToHaveAttributeAsync("aria-busy", "false");
    }

    public async Task SiehtDieMeldungDerAnwendungenAsync(string text)
    {
        await Assertions.Expect(_seite.Locator("#ba-fehler")).ToHaveTextAsync(text);
        await Assertions.Expect(_seite.Locator("#ba-fehler")).ToBeFocusedAsync();
    }

    // Tab durch die Haken: jede Station im Fenster, sichtbarer Ring mit 4,5:1, Leertaste setzt und löst den Haken.
    public async Task DieTastaturFuehrtDurchDieHakenAsync(int anzahl)
    {
        // Erst Tab von der Überschrift aus macht den Fokus zum Tastaturfokus (:focus-visible).
        await Anwendungshaken.First.FocusAsync();
        await _seite.Keyboard.PressAsync("Shift+Tab");
        await _seite.Keyboard.PressAsync("Tab");
        var ringe = new List<Ringmessung>();
        var ausserhalb = 0;
        for (var station = 0; station < anzahl; station++)
        {
            if (station > 0)
            {
                await _seite.Keyboard.PressAsync("Tab");
            }

            await Assertions.Expect(Anwendungshaken.Nth(station)).ToBeFocusedAsync();
            ringe.Add(await Feldkontrast.MissFokusringAsync());
            if (!await _seite.EvaluateAsync<bool>("() => { const r = document.activeElement.getBoundingClientRect(); return r.left >= 0 && r.right <= document.documentElement.clientWidth; }"))
            {
                ausserhalb++;
            }
        }

        var zuSchwach = ringe.Where(ring => !(ring.Kontrast >= 4.5 && ring.IstSichtbar && ring.Unterscheidbar)).ToArray();
        Assert.That(zuSchwach, Is.Empty, string.Join("; ", zuSchwach.Select(ring => $"{ring.Name}: {ring.Kontrast:0.00}:1")));
        Assert.That(ausserhalb, Is.Zero, "jede Station liegt ohne waagrechtes Scrollen im Fenster");
        await Anwendungshaken.First.FocusAsync();
        await _seite.Keyboard.PressAsync("Space");
    }

    public async Task JederTextDerAnwendungenHaelt45ZuEinInAllenThemenBei360PixelAsync(params string[] erwarteteAnfaenge)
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

    // Die Chips im Kopf des Boards: Kürzel mit Doppelpunkt und Name als Text; ohne Bindung fehlt die ganze Liste.
    public async Task SiehtDieAnwendungenImKopfAsync(params string[] chips)
    {
        var liste = _seite.Locator("#board-kopf-chips");
        if (chips.Length == 0)
        {
            await Assertions.Expect(liste).ToBeHiddenAsync();
            return;
        }

        await Assertions.Expect(liste).ToBeVisibleAsync();
        await Assertions.Expect(liste.Locator("li")).ToHaveTextAsync(chips);
        await Assertions.Expect(liste).ToHaveAttributeAsync("aria-label", "Anwendungen");
        Assert.That(await liste.Locator("a").CountAsync(), Is.Zero, "Text, kein Link");
    }

    public async Task SiehtDenLangenNamenGekuerztMitVollemTitelAsync(string kuerzel, string vollerName)
    {
        var chip = _seite.Locator($"#board-kopf-chips li.lang[data-kuerzel='{kuerzel}']");
        await Assertions.Expect(chip).ToHaveAttributeAsync("title", vollerName);
        await Assertions.Expect(chip).ToHaveAttributeAsync("tabindex", "0");
        Assert.That(await chip.EvaluateAsync<bool>("el => el.scrollWidth > el.clientWidth"), Is.True, "der lange Name ist gekürzt");
        await chip.FocusAsync();
        Assert.That(await chip.EvaluateAsync<bool>("el => getComputedStyle(el).whiteSpace === 'normal'"), Is.True, "bei Fokus voll");
    }

    public async Task SiehtDenKopfOhneWaagrechtesScrollenAsync() =>
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"), Is.True);

    // Die Registermeldung 409 in der Zeile der Anwendung (D0004): Titel, Satz, Fokus auf „Entfernen“.
    public async Task SiehtDieRegistermeldungAsync(string kuerzel, string satz)
    {
        var meldung = _seite.Locator($"#anwendung-in-gebrauch-{kuerzel}");
        await Assertions.Expect(meldung).ToHaveTextAsync("Anwendung in Gebrauch " + satz);
        await Assertions.Expect(meldung).ToHaveAttributeAsync("role", "alert");
    }

    public async Task SiehtDieSperreAsync(string titel, string text)
    {
        await Assertions.Expect(_seite.Locator("#ba-ueberschrift")).ToHaveTextAsync(titel);
        await Assertions.Expect(_seite.Locator("#ba-sperrtext")).ToHaveTextAsync(text);
        await Assertions.Expect(_seite.Locator("#ba-inhalt")).ToBeHiddenAsync();
    }

    // Die Anwendungen stehen in einer eigenen Zeile unter dem Titel; der Umschalter ist sichtbar und fokussierbar.
    public async Task SiehtDieKopfzeileGeordnetAsync()
    {
        var umschalter = _seite.Locator("#board-umschalter");
        await Assertions.Expect(umschalter).ToBeVisibleAsync();
        await umschalter.FocusAsync();
        await Assertions.Expect(umschalter).ToBeFocusedAsync();
        var chips = await _seite.Locator("#board-kopf-chips").BoundingBoxAsync();
        var titel = await _seite.Locator("#board-titelzeile").BoundingBoxAsync();
        Assert.That(chips!.Y, Is.GreaterThanOrEqualTo(titel!.Y), "die Chips stehen nicht über der Titelzeile");
        Assert.That(chips.X + chips.Width, Is.LessThanOrEqualTo(320 + 1), "die Chips liegen im Fenster");
    }

    // Muss 2 der Nacharbeit: das Telefon hat nur eine kleine Höhe; die Chips dürfen den Kartenbereich nicht verdrängen.
    public async Task StelleDasFensterAufAsync(int breite, int hoehe) => await _seite.SetViewportSizeAsync(breite, hoehe);

    public async Task SiehtDenKartenbereichMitMindesthoeheUndOeffnetDieKarteAsync(string titel, int mindesthoehe)
    {
        var bahnen = _seite.Locator("#bahnen");
        await Assertions.Expect(bahnen).ToBeVisibleAsync();
        var kasten = await bahnen.BoundingBoxAsync();
        Assert.That(kasten!.Height, Is.GreaterThanOrEqualTo(mindesthoehe), "der Kartenbereich behält eine bedienbare Höhe");
        var chips = await _seite.Locator("#board-kopf-chips").BoundingBoxAsync();
        Assert.That(chips!.Width, Is.LessThanOrEqualTo(_seite.ViewportSize!.Width), "die Chips liegen im Fenster");
        var link = _seite.Locator("#bahnen a.karte-link").Filter(new() { HasText = titel });
        await link.ClickAsync(new() { Timeout = 5000 });
        await Assertions.Expect(_seite.Locator("#aufgabe-fenster")).ToBeVisibleAsync();
    }

    // Hält die Seite auf dem gezeigten Stand: die Lesungen der Seite (Board und Register) scheitern, solange die Änderung hinter ihrem Rücken läuft. Jede Änderung meldet sich als Weckruf und löst
    // zwei Lesungen aus; erst wenn so viele gescheitert sind, wie die Änderung Weckrufe schickt, gibt die Seite das Lesen wieder frei.
    public async Task HaeltDenGezeigtenStandWaehrendAsync(string slug, int weckrufe, Func<Task> aendereHinterDemRuecken)
    {
        var gescheitert = 0;
        var lesungen = new System.Text.RegularExpressions.Regex($"/api/(boards/{slug}|anwendungen)(\\?.*)?$");
        await _seite.RouteAsync(lesungen, async route =>
        {
            Interlocked.Increment(ref gescheitert);
            await route.AbortAsync();
        });
        try
        {
            await aendereHinterDemRuecken();
            var frist = DateTime.UtcNow.AddSeconds(15);
            while (Volatile.Read(ref gescheitert) < 2 * weckrufe && DateTime.UtcNow < frist)
            {
                await Task.Delay(100);
            }

            Assert.That(Volatile.Read(ref gescheitert), Is.GreaterThanOrEqualTo(2 * weckrufe), "die Seite hat auf jeden Weckruf hin zu lesen versucht und den Stand behalten");
        }
        finally
        {
            await _seite.UnrouteAsync(lesungen);
        }
    }
}
