using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Einrichten · Klassen (R00123 F0088, Artboard D0008 #klassen): Treiber der Seite — Selektoren stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private ILocator Klassenzeilen => _seite.Locator("#bk-liste > li");

    private ILocator KlassenzeileMit(string schluessel) => _seite.Locator($"#bk-liste > li[data-schluessel='{schluessel}']");

    public async Task OeffneKlassenUeberEinrichtenAsync()
    {
        await OeffneAllgemeinUeberEinrichtenAsync();
        await _seite.Locator("#allgemein-navigation").GetByRole(AriaRole.Link, new() { Name = "Klassen", Exact = true }).ClickAsync();
        await Assertions.Expect(_seite.Locator("#bk-inhalt")).ToBeVisibleAsync();
    }

    public async Task OeffneKlassenPerAdresseAsync(string slug) =>
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}/klassen'; }}");

    // Am Handy steht „Einrichten“ im geschlossenen Kontomenü: dort führt die Adresse zur Seite.
    public async Task OeffneKlassenUeberDieAdresseAsync(string slug)
    {
        await OeffneKlassenPerAdresseAsync(slug);
        await Assertions.Expect(_seite.Locator("#bk-inhalt")).ToBeVisibleAsync();
    }

    public async Task HatKeinenKlassenreiterAsync()
    {
        await Assertions.Expect(_seite.GetByRole(AriaRole.Link, new() { Name = "Einrichten", Exact = true })).ToHaveCountAsync(0);
    }

    public async Task SiehtKeinRechtMitWegZurueckZumBoardAsync()
    {
        await Assertions.Expect(_seite.Locator("#bk-ueberschrift")).ToHaveTextAsync("Kein Recht");
        await Assertions.Expect(_seite.Locator("#bk-ueberschrift")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#bk-sperrtext")).ToHaveTextAsync("Du darfst die Klassen dieses Boards nicht einrichten.");
        await Assertions.Expect(_seite.Locator("#bk-zum-board")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#bk-inhalt")).ToBeHiddenAsync();
        await Assertions.Expect(Klassenzeilen).ToHaveCountAsync(0);
    }

    public async Task SiehtDieQuelleAsync(string aktiv, string listentitel)
    {
        await Assertions.Expect(_seite.Locator("#bk-aktiv")).ToHaveTextAsync(aktiv);
        await Assertions.Expect(_seite.Locator("#bk-listentitel")).ToHaveTextAsync(listentitel);
        await Assertions.Expect(_seite.Locator("#bk-quelle input:checked")).ToHaveCountAsync(1);
    }

    public async Task SiehtDieKlassenAsync(bool mitAktionen, params (string Schluessel, string Bezeichnung)[] erwartet)
    {
        await Assertions.Expect(Klassenzeilen).ToHaveCountAsync(erwartet.Length);
        await Assertions.Expect(Klassenzeilen.Locator("[data-bk-name]")).ToHaveTextAsync(erwartet.Select(klasse => klasse.Bezeichnung).ToArray());
        await Assertions.Expect(Klassenzeilen.Locator(".mono")).ToHaveTextAsync(erwartet.Select(klasse => klasse.Schluessel).ToArray());
        await Assertions.Expect(Klassenzeilen.Locator("button")).ToHaveCountAsync(mitAktionen ? erwartet.Length * 2 : 0);
        await Assertions.Expect(_seite.Locator("#bk-anlegen")).ToBeVisibleAsync(new() { Visible = mitAktionen });
    }

    public async Task SiehtDenLeerzustandAsync(string text)
    {
        await Assertions.Expect(_seite.Locator("#bk-leer")).ToHaveTextAsync(text);
        await Assertions.Expect(Klassenzeilen).ToHaveCountAsync(0);
    }

    public async Task SiehtDieKeineKlassenAsync()
    {
        await Assertions.Expect(_seite.Locator("#bk-keine-text")).ToHaveTextAsync("Dieses Board führt keine Klassen. Vorhandene Karten behalten ihre Klasse. Sie erscheint auf diesem Board als Text ohne Farbe.");
        await Assertions.Expect(Klassenzeilen).ToHaveCountAsync(0);
        await Assertions.Expect(_seite.Locator("#bk-anlegen")).ToBeHiddenAsync();
    }

    public async Task WaehltDieQuelleAsync(string wert) => await _seite.Locator($"#bk-quelle input[value='{wert}']").CheckAsync();

    public async Task UebernimmtDieQuelleAsync() => await _seite.Locator("#bk-quelle-senden").ClickAsync();

    public async Task SiehtDieRueckfrageAsync(string titel, string folge)
    {
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-titel")).ToHaveTextAsync(titel);
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-folge")).ToHaveTextAsync(folge);
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-abbrechen")).ToBeFocusedAsync();
    }

    public async Task BrichtDieRueckfrageAbUndDerFokusKehrtZurueckAsync(string ausloeser)
    {
        await _seite.Locator("#bk-rueckfrage-abbrechen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator(ausloeser)).ToBeFocusedAsync();
    }

    public async Task BestaetigtDieRueckfrageAsync() => await _seite.Locator("#bk-rueckfrage-senden").ClickAsync();

    public async Task BrichtDieRueckfragePerEscapeAbAsync()
    {
        await _seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage")).ToBeHiddenAsync();
    }

    public int Quellenanfragen => ApiAnfragen.Count(anfrage => Regex.IsMatch(anfrage, "^PUT /api/boards/[^/]+/klassenquelle$"));

    public int Klassenentfernungen => ApiAnfragen.Count(anfrage => Regex.IsMatch(anfrage, "^DELETE /api/boards/[^/]+/klassen/[a-z0-9-]+$"));

    public async Task LegeKlasseAnAsync(string schluessel, string bezeichnung, string farbe)
    {
        await _seite.Locator("#bk-anlegen").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bk-schluessel")).ToBeFocusedAsync();
        await _seite.Locator("#bk-schluessel").FillAsync(schluessel);
        await FuelleBezeichnungUndFarbeAsync(bezeichnung, farbe);
        await _seite.Locator("#bk-senden").ClickAsync();
    }

    // Das Formular ist nach einer Abweisung noch offen: Schlüssel, Bezeichnung und Farbe werden überschrieben, der Auslöser bleibt dort, wo er ist.
    public async Task LegeKlasseNeuAnAsync(string schluessel, string bezeichnung, string farbe)
    {
        await _seite.Locator("#bk-schluessel").FillAsync(schluessel);
        await FuelleBezeichnungUndFarbeAsync(bezeichnung, farbe);
        await _seite.Locator("#bk-senden").ClickAsync();
    }

    public async Task AendereKlasseAsync(string schluessel, string bezeichnung, string farbe)
    {
        await KlassenzeileMit(schluessel).Locator("[data-aktion='aendern']").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bk-formulartitel")).ToHaveTextAsync("Klasse ändern");
        await Assertions.Expect(_seite.Locator("#bk-bezeichnung")).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#bk-schluessel")).ToHaveAttributeAsync("readonly", "");
        await FuelleBezeichnungUndFarbeAsync(bezeichnung, farbe);
        await _seite.Locator("#bk-senden").ClickAsync();
    }

    private async Task FuelleBezeichnungUndFarbeAsync(string bezeichnung, string farbe)
    {
        await _seite.Locator("#bk-bezeichnung").FillAsync(bezeichnung);
        if (farbe.StartsWith('#'))
        {
            await _seite.Locator("#bk-hex").FillAsync(farbe);
        }
        else
        {
            await _seite.Locator($"#bk-farben input[value='{farbe}']").CheckAsync();
        }
    }

    public async Task SiehtAmFeldAsync(string feld, string meldung)
    {
        var eingabe = feld == "farbe" ? "#bk-hex" : $"#bk-{feld}";
        await Assertions.Expect(_seite.Locator($"#bk-{feld}-fehler")).ToHaveTextAsync(meldung);
        await Assertions.Expect(_seite.Locator(eingabe)).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator(eingabe)).ToHaveAttributeAsync("aria-invalid", "true");
    }

    public async Task SiehtAmKlassenformularAsync(string meldung)
    {
        await Assertions.Expect(_seite.Locator("#bk-formularfehler")).ToHaveTextAsync(meldung);
        await Assertions.Expect(_seite.Locator("#bk-formularfehler")).ToBeFocusedAsync();
    }

    public async Task DasFormularBehaeltAsync(string schluessel, string bezeichnung)
    {
        await Assertions.Expect(_seite.Locator("#bk-schluessel")).ToHaveValueAsync(schluessel);
        await Assertions.Expect(_seite.Locator("#bk-bezeichnung")).ToHaveValueAsync(bezeichnung);
        await Assertions.Expect(_seite.Locator("#bk-formular")).ToBeVisibleAsync();
    }

    public async Task BrichtDasFormularPerEscapeAbAsync()
    {
        await _seite.Locator("#bk-bezeichnung").PressAsync("Escape");
        await Assertions.Expect(_seite.Locator("#bk-formular")).ToBeHiddenAsync();
        await Assertions.Expect(_seite.Locator("#bk-anlegen")).ToBeFocusedAsync();
    }

    public async Task FokusLiegtAufKlasseAsync(string schluessel) =>
        await Assertions.Expect(KlassenzeileMit(schluessel).Locator("[data-bk-name]")).ToBeFocusedAsync();

    public async Task FrageEntfernenAsync(string schluessel, string bezeichnung, string folge)
    {
        await KlassenzeileMit(schluessel).Locator("[data-aktion='entfernen']").ClickAsync();
        await SiehtDieRueckfrageAsync($"Klasse „{bezeichnung}“ entfernen?", folge);
    }

    public async Task SiehtDieMeldungAsync(string text)
    {
        await Assertions.Expect(_seite.Locator("#bk-meldung")).ToHaveTextAsync(text);
        await Assertions.Expect(_seite.Locator("#bk-meldung")).ToBeFocusedAsync();
    }

    public async Task NenntBezeichnungenNurAlsTextAsync()
    {
        Assert.That(await _seite.EvaluateAsync<int>("() => document.querySelectorAll('#board-klassen img, #board-klassen svg').length"), Is.Zero);
        Assert.That(await _seite.EvaluateAsync<bool>("() => window.__x === undefined"), Is.True);
    }

    public async Task KlassenseiteLiestKeineBreiterAlsDasFensterAsync(int mindestgroesse)
    {
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth"), Is.False, "kein waagrechtes Scrollen");
        var zuKlein = await _seite.EvaluateAsync<string[]>("""
            (grenze) => Array.from(document.querySelectorAll('#board-klassen button, #board-klassen input[type=text]'))
                .filter(e => e.offsetParent !== null)
                .map(e => { const r = e.getBoundingClientRect(); return (r.width < grenze || r.height < grenze) ? e.textContent.trim() + ' ' + Math.round(r.width) + 'x' + Math.round(r.height) : ''; })
                .filter(t => t !== '')
            """, mindestgroesse);
        Assert.That(zuKlein, Is.Empty, $"Ziele mindestens {mindestgroesse} px");
    }

    // Befund UX und Code (Nacharbeit): was hinter der offenen Rückfrage in der Liste steht (die Seite liest auf den Weckruf nach).
    public async Task DieListeHinterDerRueckfrageFuehrtAsync(params string[] schluessel)
    {
        await Assertions.Expect(Klassenzeilen).ToHaveCountAsync(schluessel.Length);
        await Assertions.Expect(Klassenzeilen.Locator(".mono")).ToHaveTextAsync(schluessel);
    }

    public async Task SiehtDieKlasseMitBezeichnungAsync(string schluessel, string bezeichnung) =>
        await Assertions.Expect(KlassenzeileMit(schluessel).Locator("[data-bk-name]")).ToHaveTextAsync(bezeichnung);

    // Änderungen am Formular, wie ein Mensch sie macht: nur das Feld, das er anfasst.
    public async Task OeffneDasAendernAsync(string schluessel)
    {
        await KlassenzeileMit(schluessel).Locator("[data-aktion='aendern']").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bk-formulartitel")).ToHaveTextAsync("Klasse ändern");
        await Assertions.Expect(_seite.Locator("#bk-bezeichnung")).ToBeFocusedAsync();
    }

    public async Task AendertNurDieBezeichnungAsync(string bezeichnung)
    {
        await _seite.Locator("#bk-bezeichnung").FillAsync(bezeichnung);
        await _seite.Locator("#bk-senden").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bk-formular")).ToBeHiddenAsync();
    }

    public async Task DasFormularZeigtDenStandDerKlasseAsync(string bezeichnung, string farbe)
    {
        await Assertions.Expect(_seite.Locator("#bk-bezeichnung")).ToHaveValueAsync(bezeichnung);
        await Assertions.Expect(_seite.Locator($"#bk-farben input[value='{farbe}']")).ToBeCheckedAsync();
        await Assertions.Expect(_seite.Locator("#bk-formularfehler")).ToHaveTextAsync("");
    }

    public async Task AendertNurDieFarbeAsync(string farbe)
    {
        await _seite.Locator($"#bk-farben input[value='{farbe}']").CheckAsync();
        await _seite.Locator("#bk-senden").ClickAsync();
        await Assertions.Expect(_seite.Locator("#bk-formular")).ToBeHiddenAsync();
    }

    // Die Tastatur im Bestätigungsdialog: Umschalt+Tab und Tab kreisen im Dialog (Befund UX, Sollte).
    public async Task DerFokusKreistImDialogAsync()
    {
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-abbrechen")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-senden")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-abbrechen")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-senden")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(_seite.Locator("#bk-rueckfrage-abbrechen")).ToBeFocusedAsync();
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.getElementById('bk-rueckfrage').contains(document.activeElement)"), Is.True);
    }

    // Befund Code B1: die nächste Anfrage zum Quellenwechsel geht erst zum Server, wenn der Test sie freigibt — bis dahin ist die Seite „am Senden“.
    public async Task<HaltenderWeg> HaeltDieNaechsteQuellenanfrageAsync()
    {
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gehalten = 0;
        await _seite.RouteAsync("**/api/boards/*/klassenquelle", async route =>
        {
            if (Interlocked.Increment(ref gehalten) > 1)
            {
                await route.ContinueAsync();
                return;
            }

            angekommen.SetResult();
            await freigabe.Task.WaitAsync(TimeSpan.FromSeconds(30));
            await route.ContinueAsync();
        });
        return new HaltenderWeg(angekommen.Task, () => freigabe.TrySetResult());
    }

    // Jede Lesung des Boards geht erst zum Server, wenn der Test sie freigibt: er bestimmt, in welcher Reihenfolge die Antworten bei der Seite eintreffen.
    public async Task<GehalteneLesungen> HaeltDieBoardlesungenAsync()
    {
        var gehalten = new GehalteneLesungen();
        await _seite.RouteAsync(new Regex(@"/api/boards/[^/?]+(\?.*)?$"), async route =>
        {
            if (route.Request.Method != "GET")
            {
                await route.ContinueAsync();
                return;
            }

            var freigabe = gehalten.Halte();
            await freigabe.Task.WaitAsync(TimeSpan.FromSeconds(60));
            await route.ContinueAsync();
        });
        return gehalten;
    }

    // Die freigegebenen Antworten sind bei der Seite angekommen und verarbeitet (ein Rundlauf durch die Seite, danach eine kurze feste Frist): nur die Reihenfolge der Antworten, kein Urteil.
    public async Task LaesstDieFreigegebenenAntwortenEintreffenAsync()
    {
        await _seite.EvaluateAsync("() => new Promise(fertig => setTimeout(fertig, 0))");
        await Task.Delay(500);
    }

    public async Task VerlaesstDieKlassenseiteZumBoardAsync(string slug)
    {
        await _seite.EvaluateAsync($"() => {{ window.location.hash = '#/board/{slug}'; }}");
        await Assertions.Expect(_seite.Locator("#bk-inhalt")).ToBeHiddenAsync();
        await Boardsicht.IstImZustandAsync("board");
    }

    // Nach dem Wiederöffnen ist die Seite wie neu: nichts ist gesperrt oder „beschäftigt“, und die Quelle lässt sich wählen und übernehmen.
    public async Task DieKlassenseiteIstNichtGesperrtAsync()
    {
        await Assertions.Expect(_seite.Locator("#bk-quellenformular")).ToHaveAttributeAsync("aria-busy", "false");
        await Assertions.Expect(_seite.Locator("#bk-formular")).ToHaveAttributeAsync("aria-busy", "false");
        await Assertions.Expect(_seite.Locator("#bk-quelle-senden")).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(_seite.Locator("#bk-status")).ToHaveTextAsync("");
        Assert.That(await _seite.EvaluateAsync<int>("() => document.querySelectorAll('#bk-inhalt [aria-disabled=\"true\"]').length"), Is.Zero, "kein Bedienelement bleibt gesperrt");
    }

    internal sealed class GehalteneLesungen
    {
        private readonly List<TaskCompletionSource> _freigaben = [];

        public int Anzahl
        {
            get
            {
                lock (_freigaben)
                {
                    return _freigaben.Count;
                }
            }
        }

        public TaskCompletionSource Halte()
        {
            var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_freigaben)
            {
                _freigaben.Add(freigabe);
            }

            return freigabe;
        }

        public async Task WartetBisAsync(int anzahl)
        {
            var frist = DateTime.UtcNow.AddSeconds(20);
            while (Anzahl < anzahl)
            {
                Assert.That(DateTime.UtcNow, Is.LessThan(frist), $"erwartet {anzahl} gehaltene Lesungen, gehalten: {Anzahl}");
                await Task.Delay(50);
            }
        }

        // Gibt die Lesungen in der Reihenfolge ihres Beginns frei, bis die ersten n frei sind.
        public void GibFreiBis(int n)
        {
            lock (_freigaben)
            {
                foreach (var freigabe in _freigaben.Take(n))
                {
                    freigabe.TrySetResult();
                }
            }
        }
    }

    internal sealed record HaltenderWeg(Task Angekommen, Func<bool> Gibt)
    {
        public void GibFrei() => Gibt();
    }
}
