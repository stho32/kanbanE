using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Eine Teilaufgabe im Aufgabenfenster als Aufgabe ausgliedern (R00088 K12–K14, Artboard D0011 #teilaufgaben-ausgliedern-*): kennt als einziger die Selektoren des
// Menüeintrags, des Hinweises mit Verweis und des Zeilenstands „Wird ausgegliedert …“ sowie den Weg der Anfrage.
internal sealed partial class Teilaufgabenabschnitt
{
    private ILocator Ausgliederhinweis => Abschnitt.Locator(".teilaufgaben-entfernt.teilaufgaben-ausgegliedert");

    private ILocator Ausgliedereintrag(string text) => ZeileMit(text).Locator(".teilaufgaben-ausgliedern");

    public async Task WaehleAusgliedernAsync(string text)
    {
        await OeffneDasZeilenmenueAsync(text);
        await Ausgliedereintrag(text).ClickAsync();
    }

    public async Task WaehleAusgliedernBeiAnfangAsync(string anfang)
    {
        await ZeileMitAnfang(anfang).Locator(".teilaufgaben-griff").ClickAsync();
        await ZeileMitAnfang(anfang).Locator(".teilaufgaben-ausgliedern").ClickAsync();
    }

    // Menü öffnen (Enter am Griff), mit Pfeil unten in die Einträge: ↑, ↓, Entfernen, „Als Aufgabe ausgliedern“ ist der vierte, Enter wählt.
    public async Task WaehleAusgliedernPerTastaturAsync(string text)
    {
        await FokussiereGriffAsync(text);
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(ZeileMit(text).Locator(".teilaufgaben-ordnen")).ToBeVisibleAsync();
        for (var schritt = 0; schritt < 4; schritt++)
        {
            await seite.Keyboard.PressAsync("ArrowDown");
        }

        await Assertions.Expect(Ausgliedereintrag(text)).ToBeFocusedAsync();
        await seite.Keyboard.PressAsync("Enter");
    }

    public async Task MenuebietetAusgliedernAnAsync(string text, bool angeboten)
    {
        await OeffneDasZeilenmenueAsync(text);
        var erwartet = 0;
        if (angeboten)
        {
            erwartet = 1;
        }

        await Assertions.Expect(Ausgliedereintrag(text)).ToHaveCountAsync(erwartet);
    }

    // Die Einträge des Zeilenmenüs mit sichtbarem Text, in der Reihenfolge des Dokuments.
    public async Task<string[]> MenueeintraegeAsync(string text) =>
        await ZeileMit(text).Locator(".teilaufgaben-ordnen button").EvaluateAllAsync<string[]>("e => e.map(x => x.textContent)");

    public async Task<string?> NameDesEintragsAsync(string text) => await Ausgliedereintrag(text).GetAttributeAsync("aria-label");

    // Der Eintrag ist nicht im DOM (nicht versteckt, nicht gesperrt): weder als Knopf mit „ausgliedern“ im Namen noch unter seiner Klasse.
    public async Task AusgliedernFehltImGanzenAbschnittAsync()
    {
        await Assertions.Expect(Abschnitt.Locator(".teilaufgaben-ausgliedern")).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("ausgliedern", RegexOptions.IgnoreCase), IncludeHidden = true })).ToHaveCountAsync(0);
    }

    public async Task EintragIstZielgrossAsync(string text)
    {
        var eintrag = await Ausgliedereintrag(text).BoundingBoxAsync();
        var entfernen = await ZeileMit(text).Locator(".teilaufgaben-entfernen").BoundingBoxAsync();
        Assert.That(eintrag, Is.Not.Null);
        Assert.That(eintrag!.Height, Is.GreaterThanOrEqualTo(entfernen!.Height), "so hoch wie „Entfernen“");
        Assert.That(eintrag.Width, Is.GreaterThan(0));
    }

    // Die Anfragen an den Ausgliederungsweg: Pfad und Körper.
    public IReadOnlyList<(string Pfad, string? Koerper)> Ausgliederanfragen() => _anfragen
        .Where(anfrage => anfrage.Methode == "POST" && anfrage.Pfad.EndsWith("/ausgliedern", StringComparison.Ordinal))
        .Select(anfrage => (anfrage.Pfad, anfrage.Koerper)).ToArray();

    // Die Zeile steht bis zur Antwort da und zeigt „Wird ausgegliedert …“; sie lässt sich weder ordnen noch abhaken noch bearbeiten.
    public async Task ZeileWirdAusgegliedertAsync(string text)
    {
        await Assertions.Expect(ZeileMit(text).Locator(".ausgliederung-status")).ToHaveTextAsync("Wird ausgegliedert …");
        await Assertions.Expect(ZeileMit(text).Locator(".ausgliederung-status[role=status]")).ToHaveCountAsync(1);
        await Assertions.Expect(ZeileMit(text).Locator("input, .teilaufgaben-griff, .teilaufgaben-stift, .teilaufgaben-ordnen")).ToHaveCountAsync(0);
    }

    public async Task ZeileWirdNichtAusgegliedertAsync(string text) =>
        await Assertions.Expect(ZeileMit(text).Locator(".ausgliederung-status")).ToHaveCountAsync(0);

    // Der Hinweis „Als Aufgabe <Nummer> ausgegliedert. „<Titel>““: ein Status, ein Verweis (zugänglicher Name mit Nummer und Titel), „Hinweis schließen“, kein „Rückgängig“.
    public async Task ZeigtAusgliederhinweisAsync(string nummer, string titel)
    {
        var name = $"Als Aufgabe {nummer} ausgegliedert. „{titel}“";
        await Assertions.Expect(Hinweisgruppe).ToHaveCountAsync(1);
        await Assertions.Expect(Ausgliederhinweis).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweisstatus).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweisstatus).ToHaveTextAsync(name);
        await Assertions.Expect(Hinweisstatus.GetByRole(AriaRole.Link, new() { Name = name, Exact = true })).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweisschliessen).ToBeVisibleAsync();
        await Assertions.Expect(Hinweisgruppe.GetByRole(AriaRole.Button, new() { IncludeHidden = true })).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweisgruppe.GetByRole(AriaRole.Button, new() { Name = "Rückgängig", IncludeHidden = true })).ToHaveCountAsync(0);
    }

    public async Task<string?> AusgliederverweisAsync() => await Hinweisstatus.Locator("a").GetAttributeAsync("href");

    public Task KlickeAusgliederverweisAsync() => Hinweisstatus.Locator("a").ClickAsync();

    public Task FokussiereAusgliederverweisAsync() => Hinweisstatus.Locator("a").FocusAsync();

    public async Task AusgliederverweisIstFokussiertAsync() => await Assertions.Expect(Hinweisstatus.Locator("a")).ToBeFocusedAsync();

    // Der Titel steht als Text: im Hinweis gibt es genau einen Verweis (den auf die neue Aufgabe) und kein eingeschleustes Element.
    public async Task AusgliederhinweisIstReinerTextAsync()
    {
        Assert.That(await Ausgliederhinweis.Locator("img, script, iframe, style, svg").CountAsync(), Is.Zero, "der Titel ist Text, nie Markup");
        Assert.That(await Ausgliederhinweis.Locator("a").CountAsync(), Is.EqualTo(1), "die einzige Adresse ist der Verweis auf die neue Aufgabe");
        Assert.That(await seite.EvaluateAsync<bool>("() => window.__x === undefined"), Is.True, "kein Skript aus dem Titel lief");
    }

    public Task<bool> AusgliederhinweisIstImVierEckAsync() => Ausgliederhinweis.EvaluateAsync<bool>(
        "h => { const r = h.getBoundingClientRect(); return r.width > 0 && r.right <= window.innerWidth && h.scrollWidth <= h.clientWidth + 1; }");

    // Die Meldung eines Rückgängig am Hinweis, bei dem „Rückgängig“ nicht mehr angeboten wird (bereits ausgegliedert).
    public async Task RueckgaengigFehltAmHinweisAsync() =>
        await Assertions.Expect(Hinweisgruppe.GetByRole(AriaRole.Button, new() { Name = "Rückgängig", IncludeHidden = true })).ToHaveCountAsync(0);

    // Die Abweisung an der Spitze des Abschnitts, genau mit diesem Wortlaut (nicht nur als Teilstück).
    public async Task<string> AbweisungstextAsync() => await Abschnitt.Locator("#aufgabe-teilaufgaben-abweisung").TextContentAsync() ?? "";

    public async Task ZeigtHinweisMitMeldungAsync(string hinweistext, string meldung)
    {
        await Assertions.Expect(Hinweisgruppe).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweisstatus).ToHaveTextAsync(hinweistext);
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-entfernt-meldung[role=alert]")).ToHaveTextAsync(meldung);
    }

    public async Task HinweisSchliessenIstFokussiertAsync() => await Assertions.Expect(Hinweisschliessen).ToBeFocusedAsync();
}
