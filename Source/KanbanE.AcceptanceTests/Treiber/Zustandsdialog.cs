using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber „Person stilllegen und zurückholen“ (B0646, R00054, Artboard D0015 #stilllegen-*): Selektoren, Wege und Anfragezähler nur hier.
internal sealed class Zustandsdialog(IPage seite)
{
    private readonly List<string> _putadressen = [];
    private int _zustandsanfragen;
    private int _wer;

    public ILocator Rueckfrage => seite.GetByRole(AriaRole.Alertdialog);
    public ILocator Titel => seite.Locator("#person-still-titel");
    public ILocator Folgen => seite.Locator("#person-still-folgen p");
    public ILocator Abbrechen => seite.Locator("#person-still-abbrechen");
    public ILocator Stilllegen => seite.Locator("#person-still-senden");
    public ILocator Sendestatus => seite.Locator("#person-still-sendestatus");
    public ILocator Statuszeile => seite.Locator("#personen-status");

    // Die Ansageregionen im Barrierefreiheitsbaum: die Rollensuche überspringt verborgene Elemente (display:none), eine leere Region ohne Anzeige zählt hier nicht.
    public ILocator DialogRegion => seite.Locator("#person-still-sendestatus").And(seite.GetByRole(AriaRole.Status));
    public ILocator ListenRegion => seite.Locator("#personen-status").And(seite.GetByRole(AriaRole.Status));
    public ILocator NeuePerson => seite.Locator("#personen-neu");
    public ILocator Kuerzelaktion(string kuerzel) => seite.Locator($"#personen-zeilen button[data-kuerzel='{kuerzel}'][data-aktion=kuerzel]");
    public ILocator Kuerzeldialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Kürzel ändern" });
    public ILocator Anlegedialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Benutzer anlegen", Exact = true });
    public ILocator Meldung => seite.Locator("#personen-zustand-meldung");
    public ILocator Unbestaetigt => seite.Locator("#personen-zustand-unbestaetigt");
    public ILocator UnbestaetigtText => seite.Locator("#personen-zustand-unbestaetigt-text");
    public ILocator ListeNeuLaden => seite.Locator("#personen-zustand-neu");
    public ILocator Aktionskopf => seite.Locator("#personen-aktionen-kopf");
    public ILocator Zeilen => seite.Locator("#personen-zeilen [role=row]");

    public int Zustandsanfragen => Volatile.Read(ref _zustandsanfragen);

    public int Werfragen => Volatile.Read(ref _wer);

    // Die Adressen der gesendeten PUT-Anfragen, wie der Browser sie ausgehen ließ (kodiert).
    public IReadOnlyList<string> Putadressen
    {
        get
        {
            lock (_putadressen)
            {
                return _putadressen.ToList();
            }
        }
    }

    public ILocator Zeile(string name) =>
        Zeilen.Filter(new() { Has = seite.Locator(".personen-name", new() { HasTextRegex = new Regex("^" + Regex.Escape(name) + "$") }) });

    public ILocator Aktion(string name, string beschriftung) =>
        seite.GetByRole(AriaRole.Button, new() { Name = $"{beschriftung} · {name}", Exact = true });

    public ILocator ZustandsaktionDerPerson(string kuerzel) => seite.Locator($"#personen-zeilen button[data-kuerzel='{kuerzel}'][data-aktion=zustand]");

    public ILocator StillChipDerZeile(string name) => Zeile(name).Locator(".personen-still");

    public ILocator AlleZustandsaktionen => seite.Locator("#personen-zeilen button[data-aktion=zustand]");

    // Je Zeile: Name, Art, Zustand, die Beschriftungen ihrer Zustandsaktion (ohne den vorgelesenen Namen) und der sichtbare Wert der Anmeldung — die Abtastung der Rechte.
    public Task<string[]> AktionenJeZeileAsync() => seite.EvaluateAsync<string[]>("""
        () => Array.from(document.querySelectorAll('#personen-zeilen [role=row]')).map(zeile => {
          const name = zeile.querySelector('.personen-name').textContent;
          const art = zeile.querySelector('.personen-merkmale .personen-chip').textContent;
          const still = zeile.querySelector('.personen-still') !== null ? 'stillgelegt' : 'aktiv';
          const aktionen = Array.from(zeile.querySelectorAll('button[data-aktion=zustand]'))
            .map(knopf => knopf.firstChild.textContent).join('+');
          const anmeldung = Array.from(zeile.querySelector('.personen-anmeldung').childNodes)
            .filter(knoten => !(knoten.classList && (knoten.classList.contains('personen-feldname') || knoten.classList.contains('personen-vorgelesen'))))
            .map(knoten => knoten.textContent).join('');
          return [name, art, still, aktionen, anmeldung].join('|');
        })
        """);

    public Task ZaehleAnfragenAsync()
    {
        seite.Request += (_, anfrage) =>
        {
            var istZustandsweg = anfrage.Method == "PUT" && anfrage.Url.EndsWith("/zustand", StringComparison.Ordinal);
            if (istZustandsweg)
            {
                Interlocked.Increment(ref _zustandsanfragen);
                lock (_putadressen)
                {
                    _putadressen.Add(anfrage.Url);
                }
            }

            if (anfrage.Url.EndsWith("/api/wer", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref _wer);
            }
        };
        return Task.CompletedTask;
    }

    public Task VerzoegereAntwortAsync(int millisekunden) =>
        seite.RouteAsync(new Regex("/api/personen/[^/]+/zustand$"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.FallbackAsync();
        });

    public Task BeantworteMitAsync(int status, string json) =>
        seite.RouteAsync(new Regex("/api/personen/[^/]+/zustand$"), route =>
            route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = json }));

    public Task BrichAbAsync() =>
        seite.RouteAsync(new Regex("/api/personen/[^/]+/zustand$"), route => route.AbortAsync("connectionreset"));

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });

    public Task<int> ElementeAusServertextAsync() => seite.EvaluateAsync<int>(
        "() => document.querySelectorAll('#personen img, #personen svg, #personen script, #person-still-dialog img, #person-still-dialog svg').length");

    public Task<bool> MarkeGesetztAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task<string> FokusBeschreibungAsync() => seite.EvaluateAsync<string>("""
        () => { const e = document.activeElement; return e ? (e.id || (e.dataset.kuerzel + ':' + e.dataset.aktion) || e.tagName) : ''; }
        """);

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);
}
