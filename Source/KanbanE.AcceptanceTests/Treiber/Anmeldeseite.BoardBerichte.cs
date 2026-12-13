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
