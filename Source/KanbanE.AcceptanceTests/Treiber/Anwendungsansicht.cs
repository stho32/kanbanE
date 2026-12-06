using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Anwendungsansicht(IPage seite)
{
    private ILocator Liste => seite.Locator("#anwendungen-liste");
    private ILocator Feld(string name) => seite.GetByRole(AriaRole.Dialog).GetByLabel(name, new() { Exact = true });
    private ILocator Knopf(string name) => seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        var auswahl = seite.Locator("#signale-bereich");
        if (await auswahl.IsVisibleAsync())
        {
            await auswahl.SelectOptionAsync("#/instanz/anwendungen", new() { Timeout = 4000 });
        }
        else
        {
            await seite.GetByRole(AriaRole.Link, new() { Name = "Anwendungen", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        }

        await Expect(Liste).ToBeVisibleAsync();
    }

    // Ohne Recht zur Instanzverwaltung fehlt der Menüeintrag; die Adresse des Abschnitts ist trotzdem erreichbar (Lesen bleibt erlaubt).
    public async Task OeffneUeberAdresseAsync()
    {
        await seite.EvaluateAsync("hash => { window.location.hash = hash; }", "#/instanz/anwendungen");
        await Expect(Liste).ToBeVisibleAsync();
    }

    public Task PruefeLeeresRegisterAsync() => Expect(seite.Locator("#anwendungen-leer")).ToBeVisibleAsync();

    public async Task ErwarteKuerzelaktionenAsync(params Anwendungszeile[] anwendungen)
    {
        await Expect(Liste.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Kürzel ändern · ") }))
            .ToHaveCountAsync(anwendungen.Length);
        foreach (var anwendung in anwendungen)
        {
            await Expect(Kuerzelaktion(anwendung)).ToBeVisibleAsync();
        }
    }

    public async Task PruefeFolgenUndBrichAbAsync(Anwendungszeile anwendung, string neu)
    {
        var geschrieben = 0;
        void ZaehleWechsel(object? _, IRequest anfrage)
        {
            if (anfrage.Method == "PUT" && anfrage.Url.EndsWith($"/api/anwendungen/{anwendung.Kuerzel}/kuerzel", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref geschrieben);
            }
        }

        seite.Request += ZaehleWechsel;
        try
        {
            await PruefeFolgenUndSchliesseMitEscAsync(anwendung, neu);
            Assert.That(Volatile.Read(ref geschrieben), Is.Zero);
        }
        finally
        {
            seite.Request -= ZaehleWechsel;
        }
    }

    private async Task PruefeFolgenUndSchliesseMitEscAsync(Anwendungszeile anwendung, string neu)
    {
        var dialog = await PruefeFolgenAsync(anwendung, neu);
        await Expect(dialog.Folgensaetze).ToHaveTextAsync(new[]
        {
            $"Läuft ins Leere: Agenten und Skripte, die „{anwendung.Kuerzel}:…“ als Herkunft setzen, Adressen und Lesezeichen mit „{anwendung.Kuerzel}“, Schnelleingaben und Filter mit „origin:{anwendung.Kuerzel}:“.",
            "Keine Herkunft an Aufgaben.",
            $"Keine Erwähnungen von {anwendung.Kuerzel}: gefunden."
        });
        await Expect(dialog.KuerzelAendern).ToBeDisabledAsync();
        await seite.Keyboard.PressAsync("Escape");
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(Kuerzelaktion(anwendung)).ToBeFocusedAsync();
    }

    // Beobachtet jede Anfrage an die beiden Kürzelwege einer Anwendung („METHODE /api/anwendungen/…/kuerzel…“) für die Abtastungen A9/O1/O3.
    public Func<IReadOnlyList<string>> BeobachteKuerzelwege()
    {
        var anfragen = new System.Collections.Concurrent.ConcurrentQueue<string>();
        seite.Request += (_, anfrage) =>
        {
            var anfang = anfrage.Url.IndexOf("/api/anwendungen/", StringComparison.Ordinal);
            if (anfang >= 0 && anfrage.Url.Contains("/kuerzel", StringComparison.Ordinal))
            {
                anfragen.Enqueue($"{anfrage.Method} {anfrage.Url[anfang..]}");
            }
        };
        return () => anfragen.ToArray();
    }

    // A9: der Abschnitt zeigt die Zeilen, bietet aber keine Aktion „Kürzel ändern“ (Lesen bleibt, Pflege fehlt).
    public async Task ErwarteLesbareZeilenOhneKuerzelaktionAsync(params Anwendungszeile[] anwendungen)
    {
        foreach (var anwendung in anwendungen)
        {
            await Expect(Zeile(anwendung).GetByText(anwendung.Name, new() { Exact = true })).ToBeVisibleAsync();
        }

        await Expect(Liste.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
        await Expect(Liste.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Kürzel ändern") })).ToHaveCountAsync(0);
    }

    // O3: jeder Schließweg × jeder Zustand des Dialogs sendet nie den Wechsel; das Kürzel heißt danach weiter wie vorher.
    public async Task SchliesseDialogOhneZuSendenAsync(Anwendungszeile anwendung, string neu, Dialogzustand zustand, Schliessweg weg)
    {
        await Kuerzelaktion(anwendung).ClickAsync();
        var dialog = new Kuerzeldialog(seite);
        await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
        var zustaende = new Dictionary<Dialogzustand, Func<Task>>
        {
            [Dialogzustand.Eingabe] = async () => await dialog.NeuesKuerzel.FillAsync(neu),
            [Dialogzustand.FolgenGeladen] = async () =>
            {
                await dialog.PruefeFolgenAsync(neu);
                await Expect(dialog.Folgenueberschrift).ToBeFocusedAsync();
            },
            [Dialogzustand.Bestaetigt] = async () =>
            {
                await dialog.PruefeFolgenAsync(neu);
                await Expect(dialog.Folgenueberschrift).ToBeFocusedAsync();
                await dialog.Bestaetigung.CheckAsync();
            }
        };
        await zustaende[zustand]();

        switch (weg)
        {
            case Schliessweg.Escape:
                await seite.Keyboard.PressAsync("Escape");
                break;
            case Schliessweg.Abbrechen:
                await dialog.Abbrechen.ClickAsync();
                break;
            case Schliessweg.KlickAusserhalb:
                await seite.Mouse.ClickAsync(1, 1);
                await Expect(dialog.Dialog).ToBeVisibleAsync();
                await seite.Keyboard.PressAsync("Escape");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(weg), weg, "Ein neuer Schließweg braucht seinen Fall.");
        }

        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(Kuerzelaktion(anwendung)).ToBeFocusedAsync();
    }

    // O1: die Liste kommt aus einer gefälschten Antwort mit Kürzeln, die einen Pfad umbauen würden; geprüft wird jede gesendete Anfrage.
    public async Task FaelscheDieListeUndDieKuerzelwegeAsync(IReadOnlyList<Anwendungszeile> zeilen)
    {
        var liste = System.Text.Json.JsonSerializer.Serialize(new
        {
            anwendungen = zeilen.Select(zeile => new { kuerzel = zeile.Kuerzel, name = zeile.Name, repository = zeile.Repository })
        });
        await seite.RouteAsync(new Regex(@"/api/anwendungen(/.*)?$"), async route =>
        {
            var url = route.Request.Url;
            var istListe = route.Request.Method == "GET" && url.EndsWith("/api/anwendungen", StringComparison.Ordinal);
            if (istListe)
            {
                await route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = liste });
                return;
            }

            if (url.Contains("/kuerzel-folgen?", StringComparison.Ordinal))
            {
                await route.FulfillAsync(new() { Status = 200, ContentType = "application/json",
                    Body = """{"aufgabenMitHerkunft":0,"aufgabenMitErwaehnung":0,"infobereicheMitErwaehnung":0}""" });
                return;
            }

            if (route.Request.Method == "PUT" && url.EndsWith("/kuerzel", StringComparison.Ordinal))
            {
                await route.FulfillAsync(new() { Status = 200, ContentType = "application/json",
                    Body = """{"kuerzel":"ky","name":"Gefälscht","repository":null}""" });
                return;
            }

            await route.ContinueAsync();
        });
    }

    public async Task WechsleOhneAntwortAnDenServerAsync(Anwendungszeile anwendung, string neu)
    {
        var dialog = await PruefeFolgenAsync(anwendung, neu);
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
    }

    public async Task PruefeWarnungMitZahlenAsync(Anwendungszeile anwendung, string neu, string herkunftssatz, string erwaehnungssatz)
    {
        var dialog = await PruefeFolgenAsync(anwendung, neu);
        await Expect(dialog.Folgensaetze).ToHaveTextAsync(new[]
        {
            $"Läuft ins Leere: Agenten und Skripte, die „{anwendung.Kuerzel}:…“ als Herkunft setzen, Adressen und Lesezeichen mit „{anwendung.Kuerzel}“, Schnelleingaben und Filter mit „origin:{anwendung.Kuerzel}:“.",
            herkunftssatz,
            erwaehnungssatz
        });
        await Expect(dialog.Sperre).ToContainTextAsync($"„{anwendung.Kuerzel}“ wird nie wieder frei, auch nicht für „{anwendung.Name}“.");
        await Expect(dialog.KuerzelAendern).ToBeDisabledAsync();
        await dialog.Bestaetigung.CheckAsync();
        await Expect(dialog.KuerzelAendern).ToBeEnabledAsync();
        await seite.Keyboard.PressAsync("Escape");
        await Expect(dialog.Dialog).ToBeHiddenAsync();
    }

    public async Task ErwarteHinweiseAmKuerzelAsync(Anwendungszeile vorhandene)
    {
        await Knopf("+ Anwendung").ClickAsync();
        var hinweis = seite.Locator("#anwendung-kuerzel-hilfe");
        await Expect(hinweis).ToHaveTextAsync(
            "1 bis 8 Zeichen: Kleinbuchstaben a–z und Ziffern 0–9. Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.");
        await Expect(hinweis).Not.ToContainTextAsync("fest");
        await Knopf("Abbrechen").ClickAsync();
        await Zeile(vorhandene).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" ändern$") }).ClickAsync();
        await Expect(hinweis).ToHaveTextAsync("Das Kürzel änderst du mit „Kürzel ändern“ in der Liste.");
        await Expect(hinweis).Not.ToContainTextAsync("fest");
        await Knopf("Abbrechen").ClickAsync();
    }

    // B0779: 400/409 stehen in Worten am Feld, die Eingabe bleibt und das Feld behält den Fokus; die Warnung erscheint nicht.
    public async Task PruefeFeldmeldungAsync(Anwendungszeile anwendung, string eingabe, string meldung)
    {
        await Kuerzelaktion(anwendung).ClickAsync();
        var dialog = new Kuerzeldialog(seite);
        await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
        await dialog.PruefeFolgenAsync(eingabe);
        await Expect(dialog.Feldfehler).ToHaveTextAsync(meldung);
        await Expect(dialog.NeuesKuerzel).ToHaveValueAsync(eingabe);
        await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
        await Expect(dialog.NeuesKuerzel).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(dialog.Folgen).ToBeHiddenAsync();
        await Expect(dialog.FolgenPruefen).ToBeEnabledAsync();
        await seite.Keyboard.PressAsync("Escape");
        await Expect(dialog.Dialog).ToBeHiddenAsync();
    }

    // Die Anwendung bekam hinter dem offenen Dialog ein neues Kürzel: 404 in Worten, nur „Liste neu laden“ bleibt, nie ein stilles Umleiten.
    public async Task PruefeVeralteteAnwendungImDialogAsync(Anwendungszeile anwendung, Func<Task> aendereHinterDemRuecken, Anwendungszeile jetzt)
    {
        await Kuerzelaktion(anwendung).ClickAsync();
        var dialog = new Kuerzeldialog(seite);
        await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
        await aendereHinterDemRuecken();
        var schreibanfragen = BeobachteKuerzelwege();

        await dialog.PruefeFolgenAsync("kz");

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync("Diese Anwendung ist unter dem bisherigen Kürzel nicht mehr verfügbar.");
        await Expect(dialog.ListeNeuLaden).ToBeVisibleAsync();
        await Expect(dialog.FolgenPruefen).ToBeHiddenAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        await dialog.ListeNeuLaden.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(Zeile(jetzt)).ToBeVisibleAsync();
        await Expect(seite.Locator("#anwendungen-titel")).ToBeFocusedAsync();
        await Expect(Zeile(anwendung)).ToHaveCountAsync(0);
        Assert.That(schreibanfragen().Where(anfrage => anfrage.StartsWith("PUT", StringComparison.Ordinal)), Is.Empty);
    }

    // CR-M1: die Warnung meint die Anwendung von damals. Steht das Kürzel beim Bestätigen für eine andere, bleibt alles stehen:
    // eine Meldung in Worten, nur „Liste neu laden“, genau eine (abgewiesene) Schreibanfrage.
    public async Task PruefeAusgetauschteAnwendungNachWarnungAsync(Anwendungszeile anwendung, string neu, Func<Task> tausche, Anwendungszeile jetzt)
    {
        var dialog = await PruefeFolgenAsync(anwendung, neu);
        await dialog.Bestaetigung.CheckAsync();
        await tausche();
        var kuerzelwege = BeobachteKuerzelwege();

        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync("Unter diesem Kürzel gibt es jetzt eine andere Anwendung. Lade die Liste neu, bevor du ein Kürzel änderst.");
        await Expect(dialog.ListeNeuLaden).ToBeVisibleAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        await Expect(dialog.FolgenPruefen).ToBeHiddenAsync();
        await Expect(dialog.Folgen).ToBeHiddenAsync();
        Assert.That(kuerzelwege().Select(anfrage => anfrage.Split(' ')[0]), Is.EqualTo(new[] { "PUT" }), "genau die eine abgewiesene Schreibanfrage");
        await dialog.ListeNeuLaden.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(Zeile(jetzt)).ToBeVisibleAsync();
    }

    // Der Server meldet 412 mit dem Code des Namensraums der Personen: der Dialog der Anwendungen sagt nichts über ein Ziel,
    // nur die allgemeine Abweisung (Angriffsmatrix I0201 G32); der Zielsatz kommt aus dem Auftrag je Ziel, nie aus dem Baustein.
    public async Task PruefeAllgemeineAbweisungBeiCodeDerPersonenAsync(Anwendungszeile anwendung, string neu)
    {
        var dialog = new Kuerzeldialog(seite);
        await dialog.MeldeAusgetauschtesZielAsync("person.ausgetauscht");
        await Kuerzelaktion(anwendung).ClickAsync();
        await dialog.PruefeFolgenAsync(neu);
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync("Die Änderung konnte nicht bestätigt werden. Lade die Liste neu, bevor du es erneut versuchst.");
        await Expect(dialog.Dialogmeldung).Not.ToContainTextAsync("Person");
        await Expect(dialog.ListeNeuLaden).ToBeVisibleAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
    }

    // UX-M1: im Neuladezustand (404 oder unbestätigter Wechsel) sendet Enter im schreibgeschützten Feld nichts: keine Anfrage,
    // keine neue Warnung, die Meldung bleibt, „Liste neu laden“ bleibt der einzige Weg.
    public async Task PruefeEnterImNeuladezustandAsync(Anwendungszeile anwendung, Neuladezustand zustand, Func<Task> aendereHinterDemRuecken)
    {
        var dialog = new Kuerzeldialog(seite);
        string meldung;
        if (zustand == Neuladezustand.Unbekannt)
        {
            await Kuerzelaktion(anwendung).ClickAsync();
            await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
            await aendereHinterDemRuecken();
            await dialog.PruefeFolgenAsync("kz");
            meldung = "Diese Anwendung ist unter dem bisherigen Kürzel nicht mehr verfügbar.";
        }
        else
        {
            await seite.RouteAsync("**/api/anwendungen/*/kuerzel", route => route.AbortAsync());
            await PruefeFolgenAsync(anwendung, "kz");
            await dialog.Bestaetigung.CheckAsync();
            await dialog.KuerzelAendern.ClickAsync();
            meldung = "Die Änderung konnte nicht bestätigt werden. Lade die Liste neu, bevor du es erneut versuchst.";
        }

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync(meldung);
        await Expect(dialog.ListeNeuLaden).ToBeVisibleAsync();
        var kuerzelwege = BeobachteKuerzelwege();

        await dialog.NeuesKuerzel.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await seite.WaitForTimeoutAsync(400);

        Assert.That(kuerzelwege(), Is.Empty, $"{zustand}: Enter sendet nichts");
        await Expect(dialog.Dialogmeldung).ToHaveTextAsync(meldung);
        await Expect(dialog.ListeNeuLaden).ToBeVisibleAsync();
        await Expect(dialog.Folgen).ToBeHiddenAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        await Expect(dialog.FolgenPruefen).ToBeHiddenAsync();
    }

    // UX-M2: bei den engen Breiten bleibt der Name lesbar (höchstens zwei Zeilen), jede der drei Aktionen sichtbar und
    // anklickbar (das Element in der Mitte des Knopfes ist der Knopf), und die Seite läuft nicht waagerecht über.
    public async Task ErwarteLesbareZeilenMitErreichbarenAktionenAsync(params Anwendungszeile[] anwendungen)
    {
        foreach (var anwendung in anwendungen)
        {
            var zeile = Zeile(anwendung);
            await Expect(zeile).ToBeVisibleAsync();
            var messung = await zeile.EvaluateAsync<System.Text.Json.JsonElement>("""
                zeile => {
                  const bereich = document.createRange();
                  bereich.selectNodeContents(zeile.querySelector('strong'));
                  const zeilen = new Set([...bereich.getClientRects()].map(r => Math.round(r.top)));
                  const knoepfe = [...zeile.querySelectorAll('button')].map(knopf => {
                    const r = knopf.getBoundingClientRect();
                    const treffer = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
                    return { sichtbar: r.width > 0 && r.height > 0 && r.left >= 0 && r.right <= window.innerWidth,
                             erreichbar: treffer === knopf || knopf.contains(treffer) };
                  });
                  const wurzel = document.documentElement;
                  return { namenszeilen: zeilen.size, knoepfe, ueberlauf: wurzel.scrollWidth - wurzel.clientWidth };
                }
                """);
            Assert.That(messung.GetProperty("namenszeilen").GetInt32(), Is.InRange(1, 2), $"{anwendung.Name}: Name höchstens zweizeilig");
            var knoepfe = messung.GetProperty("knoepfe").EnumerateArray().ToArray();
            Assert.That(knoepfe, Has.Length.EqualTo(4), $"{anwendung.Name}: vier Aktionen (Kürzel ändern, Ändern, Remotes, Entfernen)");
            Assert.That(knoepfe.Select(knopf => knopf.GetProperty("sichtbar").GetBoolean()), Is.All.True, $"{anwendung.Name}: Aktionen sichtbar");
            Assert.That(knoepfe.Select(knopf => knopf.GetProperty("erreichbar").GetBoolean()), Is.All.True, $"{anwendung.Name}: Aktionen erreichbar");
            Assert.That(messung.GetProperty("ueberlauf").GetInt32(), Is.LessThanOrEqualTo(0), "kein waagerechter Überlauf der Seite");
        }
    }

    public async Task BestaetigeKuerzelwechselAsync(Anwendungszeile anwendung, string neu)
    {
        var dialog = await PruefeFolgenAsync(anwendung, neu);
        await dialog.Bestaetigung.CheckAsync();
        await SendeEinmalTrotzDoppelklickAsync(dialog, anwendung);
        await Expect(seite.Locator("#anwendungen-erfolg")).ToHaveTextAsync($"„{anwendung.Name}“ heißt jetzt {neu}.");
        await Expect(Kuerzelaktion(anwendung with { Kuerzel = neu })).ToBeFocusedAsync();
    }

    public async Task PruefeFremdtextBeimKuerzelwechselAsync(Anwendungszeile anwendung, string neu)
    {
        var dialog = await PruefeFolgenAsync(anwendung, neu);
        await ErwarteIsoliertenNamenAsync(dialog.Personenzeile, anwendung.Name);
        await ErwarteIsoliertenNamenAsync(dialog.Sperre, anwendung.Name);
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        var erfolg = seite.Locator("#anwendungen-erfolg");
        await Expect(erfolg).ToHaveTextAsync($"„{anwendung.Name}“ heißt jetzt {neu}.");
        await ErwarteIsoliertenNamenAsync(erfolg, anwendung.Name);
    }

    private static async Task ErwarteIsoliertenNamenAsync(ILocator zeile, string name)
    {
        var namensfeld = zeile.Locator("bdi").Filter(new() { HasTextRegex = new Regex($"^{Regex.Escape(name)}$") });
        await Expect(namensfeld).ToBeVisibleAsync();
        await Expect(namensfeld.Locator("*")).ToHaveCountAsync(0);
        await Expect(namensfeld).ToHaveCSSAsync("unicode-bidi", "isolate");
    }

    public async Task WechsleErstNachNeuerBestaetigungAsync(Anwendungszeile anwendung, string zuerst, string danach)
    {
        var anfragen = new System.Collections.Concurrent.ConcurrentQueue<string>();
        void MerkeAnfrage(object? _, IRequest anfrage)
        {
            var ziel = new Uri(anfrage.Url).PathAndQuery;
            if (ziel.EndsWith("/kuerzel", StringComparison.Ordinal) || ziel.Contains("/kuerzel-folgen?", StringComparison.Ordinal))
            {
                anfragen.Enqueue($"{anfrage.Method} {ziel}");
            }
        }

        seite.Request += MerkeAnfrage;
        try
        {
            var dialog = await PruefeFolgenAsync(anwendung, zuerst);
            await dialog.Bestaetigung.CheckAsync();
            await dialog.NeuesKuerzel.FillAsync(danach);
            await Expect(dialog.Folgen).ToBeHiddenAsync();
            await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
            await dialog.FolgenPruefen.ClickAsync();
            await Expect(dialog.Folgen).ToBeVisibleAsync();
            await Expect(dialog.Bestaetigung).Not.ToBeCheckedAsync();
            await Expect(dialog.KuerzelAendern).ToBeDisabledAsync();
            await dialog.Bestaetigung.CheckAsync();
            await dialog.KuerzelAendern.ClickAsync();
            await Expect(dialog.Dialog).ToBeHiddenAsync();
            await Expect(Kuerzelaktion(anwendung with { Kuerzel = danach })).ToBeFocusedAsync();
            var zielpfad = $"/api/anwendungen/{anwendung.Kuerzel}";
            Assert.That(anfragen, Is.EqualTo(new[]
            {
                $"GET {zielpfad}/kuerzel-folgen?neu={zuerst}", $"GET {zielpfad}/kuerzel-folgen?neu={danach}", $"PUT {zielpfad}/kuerzel"
            }));
        }
        finally
        {
            seite.Request -= MerkeAnfrage;
        }
    }

    private async Task SendeEinmalTrotzDoppelklickAsync(Kuerzeldialog dialog, Anwendungszeile anwendung)
    {
        var pfad = $"**/api/anwendungen/{anwendung.Kuerzel}/kuerzel";
        var eingetroffen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        Func<IRoute, Task> halteWechsel = async route =>
        {
            Interlocked.Increment(ref anfragen);
            eingetroffen.TrySetResult();
            await freigabe.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await route.ContinueAsync();
        };
        await seite.RouteAsync(pfad, halteWechsel);
        try
        {
            await dialog.KlickeKuerzelAendernZweimalSofortAsync();
            await eingetroffen.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Expect(dialog.KuerzelAendern).ToBeDisabledAsync();
            freigabe.SetResult();
            await Expect(dialog.Dialog).ToBeHiddenAsync();
            Assert.That(Volatile.Read(ref anfragen), Is.EqualTo(1));
        }
        finally
        {
            freigabe.TrySetResult();
            await seite.UnrouteAsync(pfad, halteWechsel);
        }
    }

    private async Task<Kuerzeldialog> PruefeFolgenAsync(Anwendungszeile anwendung, string neu)
    {
        await Kuerzelaktion(anwendung).ClickAsync();
        var dialog = new Kuerzeldialog(seite);
        await Expect(dialog.NeuesKuerzel).ToBeFocusedAsync();
        await dialog.PruefeFolgenAsync(neu);
        await Expect(dialog.Folgenueberschrift).ToBeFocusedAsync();
        return dialog;
    }

    private ILocator Kuerzelaktion(Anwendungszeile anwendung) =>
        Zeile(anwendung).GetByRole(AriaRole.Button, new() { Name = $"Kürzel ändern · {anwendung.Name}", Exact = true });

    public async Task LegeAnAsync(Anwendungszeile anwendung)
    {
        await Knopf("+ Anwendung").ClickAsync();
        await Expect(Feld("Kürzel")).ToBeFocusedAsync();
        await Feld("Kürzel").FillAsync(anwendung.Kuerzel);
        await FuellNameUndTextAsync(anwendung);
        await Knopf("Anwendung anlegen").ClickAsync();
    }

    public async Task AendereBeiFestemKuerzelAsync(Anwendungszeile anwendung)
    {
        await Zeile(anwendung).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" ändern$") }).ClickAsync();
        await Expect(Feld("Kürzel")).ToHaveAttributeAsync("readonly", "");
        await Expect(Feld("Kürzel")).ToHaveValueAsync(anwendung.Kuerzel);
        await Expect(seite.GetByText("Das Kürzel änderst du mit „Kürzel ändern“ in der Liste.",
            new() { Exact = true })).ToBeVisibleAsync();
        await FuellNameUndTextAsync(anwendung);
        await Knopf("Speichern").ClickAsync();
    }

    public async Task AendereLetzteZeilePerTastaturUndPruefeSichtbarenFokusAsync(Anwendungszeile geaendert)
    {
        var aendern = Zeile(geaendert).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" ändern$") });
        await aendern.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Expect(Feld("Name")).ToBeFocusedAsync();
        await Feld("Name").FillAsync(geaendert.Name);
        await Feld("Name").PressAsync("Enter");
        await Expect(seite.Locator("#anwendungen-erfolg")).ToBeVisibleAsync();

        var zeile = seite.Locator("#anwendung-zeilen > li:focus");
        await Expect(zeile).ToHaveCountAsync(1);
        await Expect(zeile).ToContainTextAsync(geaendert.Name);
        var sichtbar = await zeile.EvaluateAsync<bool>(
            "z => { const r = z.getBoundingClientRect(); return r.top >= 0 && r.bottom <= window.innerHeight && z.matches(':focus-visible'); }");
        Assert.That(sichtbar, Is.True, "geänderte Zeile samt Fokusring liegt nicht im Sichtbereich");
    }

    public async Task WechsleZuBereichUndPruefeKopfAsync(string bereich)
    {
        await seite.EvaluateAsync("hash => { window.location.hash = hash; }", $"#/instanz/{bereich}");
        await Expect(seite.Locator($"#{bereich}-liste")).ToBeVisibleAsync();
        var breiten = await seite.EvaluateAsync<int[]>(
            "() => [document.documentElement.scrollWidth, window.innerWidth, Math.ceil(document.getElementById('kontoknopf').getBoundingClientRect().right)]");
        Assert.That(breiten[0], Is.LessThanOrEqualTo(breiten[1]), $"{bereich}: Dokument breiter als der Sichtbereich");
        Assert.That(breiten[2], Is.LessThanOrEqualTo(breiten[1]), $"{bereich}: Kontoknopf ragt aus dem Sichtbereich");
    }

    public async Task PruefeReinenTextAsync(Anwendungszeile anwendung)
    {
        var zeile = Zeile(anwendung);
        await Expect(zeile.GetByText(anwendung.Name, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(zeile.GetByRole(AriaRole.Link)).ToHaveCountAsync(0);
        var text = anwendung.Repository;
        if (text is null)
        {
            text = "Keine Notiz.";
        }

        var textfeld = zeile.Locator("[data-repositorytext]");
        await Expect(textfeld).ToHaveTextAsync(text);
        await Expect(textfeld.Locator("*")).ToHaveCountAsync(0);
    }

    public async Task PruefeKuerzelkonfliktUndBrichAbAsync(string kuerzel, string name)
    {
        await Expect(seite.GetByText("Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Feld("Kürzel")).ToBeFocusedAsync();
        await Expect(Feld("Kürzel")).ToHaveValueAsync(kuerzel);
        await Expect(Feld("Name")).ToHaveValueAsync(name);
        await Knopf("Abbrechen").ClickAsync();
        await Expect(Knopf("+ Anwendung")).ToBeFocusedAsync();
    }

    public async Task EntferneNachAbbruchUndBestaetigungAsync(Anwendungszeile anwendung)
    {
        var entferne = Zeile(anwendung).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" entfernen$") });
        var dialog = seite.GetByRole(AriaRole.Alertdialog);
        await entferne.ClickAsync();
        var abbruch = dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" });
        await Expect(abbruch).ToBeFocusedAsync();
        await abbruch.ClickAsync();
        await Expect(entferne).ToBeFocusedAsync();
        await entferne.ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Entfernen", Exact = true }).ClickAsync();
        await PruefeFehltAsync(anwendung);
    }

    // 409 anwendung.verwendet (PO #108, D0004 #anwendungen-in-gebrauch): der Eintrag bleibt, die Meldung steht als Text in seiner Zeile.
    public async Task EntferneInGebrauchAsync(Anwendungszeile anwendung, string satz)
    {
        var entferne = Zeile(anwendung).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" entfernen$") });
        await entferne.ClickAsync();
        await seite.GetByRole(AriaRole.Alertdialog).GetByRole(AriaRole.Button, new() { Name = "Entfernen", Exact = true }).ClickAsync();
        var meldung = Zeile(anwendung).GetByRole(AriaRole.Alert);
        await Expect(meldung).ToHaveTextAsync("Anwendung in Gebrauch " + satz);
        await Expect(meldung.Locator("b")).ToHaveTextAsync("Anwendung in Gebrauch");
        await Expect(meldung.Locator("*")).ToHaveCountAsync(2);
        await Expect(entferne).ToBeFocusedAsync();
        await Expect(entferne).ToHaveAttributeAsync("aria-describedby", await meldung.GetAttributeAsync("id") ?? "");
        await Expect(seite.GetByRole(AriaRole.Alertdialog)).ToBeHiddenAsync();
    }

    public async Task<bool> SkriptLiefAsync() => await seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public async Task PruefeFehltAsync(Anwendungszeile anwendung)
    {
        await Expect(Liste).ToBeVisibleAsync();
        await Expect(Zeile(anwendung)).ToHaveCountAsync(0);
    }

    public async Task PruefeVerzoegertenRechtsverlustAsync(Anwendungszeile neue, Anwendungszeile bestehende)
    {
        var unterwegs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antworte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        await seite.RouteAsync("**/api/anwendungen", async route =>
        {
            if (route.Request.Method != "POST")
            {
                await route.ContinueAsync();
                return;
            }

            Interlocked.Increment(ref anfragen);
            unterwegs.TrySetResult();
            await antworte.Task;
            await route.FulfillAsync(new() { Status = 403, Json = new { fehler = "recht.fehlt" } });
        });

        try
        {
            await LegeAnAsync(neue);
            await unterwegs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Expect(Feld("Name")).ToHaveAttributeAsync("readonly", "");
            await Feld("Name").PressAsync("Enter");
            antworte.SetResult();

            await Expect(seite.GetByRole(AriaRole.Dialog)).ToBeHiddenAsync();
            await Expect(seite.GetByText("Du darfst das Register der Anwendungen nicht mehr pflegen. Nur der Superadmin ändert es. Die Liste bleibt zum Lesen.",
                new() { Exact = true })).ToBeFocusedAsync();
            await PruefeReinenTextAsync(bestehende);
            await Expect(Knopf("+ Anwendung")).ToBeHiddenAsync();
            await Expect(Liste.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
            await Expect(seite.Locator("#signale-superadmin")).ToBeHiddenAsync();
            Assert.That(Volatile.Read(ref anfragen), Is.EqualTo(1));
        }
        finally
        {
            antworte.TrySetResult();
        }
    }

    private async Task FuellNameUndTextAsync(Anwendungszeile anwendung)
    {
        await Feld("Name").FillAsync(anwendung.Name);
        var repository = anwendung.Repository;
        if (repository is null)
        {
            repository = "";
        }

        await Feld("Notiz").FillAsync(repository);
    }

    private ILocator Zeile(Anwendungszeile anwendung) => Liste.GetByRole(AriaRole.Listitem)
        .Filter(new() { Has = seite.GetByText(anwendung.Kuerzel, new() { Exact = true }) });
}

public enum Neuladezustand
{
    Unbekannt,
    Netzabbruch
}

internal enum Dialogzustand
{
    Eingabe,
    FolgenGeladen,
    Bestaetigt
}

internal enum Schliessweg
{
    Escape,
    Abbrechen,
    KlickAusserhalb
}
