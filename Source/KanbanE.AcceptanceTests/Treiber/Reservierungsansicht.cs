using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// R00165 (I0074, F0153): Schloss an der Karte, Zugang „Reservierungen (n)“ im Kopf des Boards und das Fenster mit der Liste, wie der Mensch sie im Browser bedient.
internal sealed class Reservierungsansicht(IPage seite)
{
    public ILocator Zugang => seite.Locator("#reservierungen-zugang");

    public ILocator Fenster => seite.Locator("#reservierungen-fenster");

    public ILocator Inhalt => seite.Locator("#reservierungen-inhalt");

    public ILocator Zeilen => seite.Locator("#reservierungen-inhalt tbody tr");

    public ILocator Schloesser => seite.Locator("#bahnen .ka .rv-schloss");

    public ILocator Ansage => seite.Locator("#reservierungen-ansage");

    public ILocator Meldung => seite.Locator("#reservierungen-inhalt [role=alert]");

    public ILocator Freigeben => seite.Locator("#reservierungen-inhalt button[data-aufgabe]");

    public ILocator Schliessen => seite.Locator("#reservierungen-schliessen");

    public Task OeffneAsync() => Zugang.ClickAsync();

    public Task StelleUhrAsync(DateTime jetztUtc) => seite.Clock.SetFixedTimeAsync(jetztUtc);

    // Zählt die Elemente, die aus fremdem Text hätten entstehen können (die Seite selbst baut keine img, iframe, script oder Elemente mit Ereignis-Handler).
    public Task<int> FremdeElementeAsync() => seite.EvaluateAsync<int>("""
        () => document.querySelectorAll('#bahnen img, #bahnen iframe, #bahnen script, #bahnen [onerror], #bahnen [onload], #bahnen [onmouseover], '
            + '#reservierungen-fenster img, #reservierungen-fenster iframe, #reservierungen-fenster script, #reservierungen-fenster [onerror], '
            + '#reservierungen-fenster [onload], #reservierungen-fenster [onmouseover], #reservierungen-ansage > *').length
        """);

    // Der größte Breitenüberlauf der Seite und die kleinste Höhe der sichtbaren Bedienziele im Fenster.
    public Task<double[]> MasseAsync() => seite.EvaluateAsync<double[]>("""
        () => {
          const ziele = Array.from(document.querySelectorAll('#reservierungen-fenster button, #reservierungen-fenster a, #reservierungen-zugang')).filter(e => e.getClientRects().length > 0);
          return [document.documentElement.scrollWidth - document.documentElement.clientWidth, Math.min(...ziele.map(e => e.getBoundingClientRect().height))];
        }
        """);

    private const string ListenMuster = "**/api/boards/*/reservierungen*";
    private const string FreigabeMuster = "**/api/aufgaben/*/reservierung*";

    // Ein Fake für die Liste: antwortet mit Status und Körper nach der Anfrage (der Aufrufer sieht daran „nach=“).
    public Task FakeListeAsync(Func<IRequest, (int Status, string Koerper)> antwort) =>
        seite.RouteAsync(ListenMuster, route =>
        {
            var (status, koerper) = antwort(route.Request);
            return route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = koerper });
        });

    public Task EntferneListenfakeAsync() => seite.UnrouteAsync(ListenMuster);

    // Ein Fake für das Freigeben: verzögert, dann Antwort; null heißt Netzfehler.
    public Task FakeFreigabeAsync(int verzoegerungInMillisekunden, Func<IRequest, (int Status, string Koerper)?> antwort) =>
        seite.RouteAsync(FreigabeMuster, async route =>
        {
            await Task.Delay(verzoegerungInMillisekunden);
            var gewaehlt = antwort(route.Request);
            if (gewaehlt is null)
            {
                await route.AbortAsync();
                return;
            }

            await route.FulfillAsync(new() { Status = gewaehlt.Value.Status, ContentType = "application/json", Body = gewaehlt.Value.Koerper });
        });

    public Task EntferneFreigabefakeAsync() => seite.UnrouteAsync(FreigabeMuster);
}
