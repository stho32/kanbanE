using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Erledigte Teilaufgaben gesammelt entfernen (R00087 K4–K9, Artboard D0011 #teilaufgaben-sammeln-*): kennt als einziger Selektor, Namen und Wortlaut des
// Sammelknopfs, seiner Meldung und der Mengenanfragen.
internal sealed partial class Teilaufgabenabschnitt
{
    private ILocator Sammelknopf => Abschnitt.Locator("#aufgabe-teilaufgaben-sammeln");

    private ILocator Sammelerneut => Abschnitt.Locator("#aufgabe-teilaufgaben-sammeln-erneut");

    public async Task SammelknopfZeigtAsync(int anzahl)
    {
        var name = $"Erledigte entfernen ({anzahl})";
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { Name = name, Exact = true })).ToHaveCountAsync(1);
        await Assertions.Expect(Sammelknopf).ToHaveTextAsync(name);
    }

    // Der Knopf ist nicht im DOM (nicht versteckt, nicht gesperrt): weder unter seiner Kennung noch als Knopf mit „entfernen“ im Namen.
    public async Task SammelknopfFehltAsync()
    {
        await Assertions.Expect(Sammelknopf).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Erledigte entfernen", RegexOptions.IgnoreCase), IncludeHidden = true })).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("entfernen", RegexOptions.IgnoreCase), IncludeHidden = true })).ToHaveCountAsync(0);
    }

    public Task KlickeSammelnAsync() => Sammelknopf.ClickAsync();

    // Playwright wartet bei `aria-disabled` auf einen freien Knopf; der erzwungene Klick drückt den gesperrten wirklich.
    public Task KlickeGesperrtenSammelknopfAsync() => Sammelknopf.ClickAsync(new() { Force = true });

    // Schmaler Schirm: der Sammelknopf bricht unter den Schalter um, sein Entfernen rückt die Liste nach oben.
    public Task SetzeSchirmbreiteAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public Task DoppelklickeSammelnAsync() => Sammelknopf.ClickAsync(new() { ClickCount = 2 });

    public Task FokussiereSammelknopfAsync() => Sammelknopf.FocusAsync();

    public async Task SammelknopfHatFokusAsync() => await Assertions.Expect(Sammelknopf).ToBeFocusedAsync();

    public async Task SammelknopfIstGesperrtAsync(bool gesperrt)
    {
        if (gesperrt)
        {
            await Assertions.Expect(Sammelknopf).ToHaveAttributeAsync("aria-disabled", "true");
            return;
        }

        await Assertions.Expect(Sammelknopf).Not.ToHaveAttributeAsync("aria-disabled", "true");
    }

    // Meldung und „Erneut versuchen“ einer nicht bestätigten Sammelaktion: genau einmal im Abschnitt, am Sammelknopf (nicht je Zeile).
    public async Task ZeigtSammelmeldungAsync(string text)
    {
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-teilaufgaben-sammeln-meldung")).ToHaveTextAsync(text);
        await Assertions.Expect(Abschnitt.Locator("[role=alert]")).ToHaveCountAsync(1);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true })).ToHaveCountAsync(1);
        await Assertions.Expect(Sammelerneut).ToBeVisibleAsync();
        await Assertions.Expect(Zeilen.Locator(".teilaufgaben-meldung")).ToHaveCountAsync(0);
    }

    public Task KlickeSammelnErneutAsync() => Sammelerneut.ClickAsync();

    // Die Anfragen an den Mengenweg `POST …/teilaufgaben/entfernen`, mit Körper.
    public IReadOnlyList<string?> Mengenkoerper() => _anfragen
        .Where(anfrage => anfrage.Methode == "POST" && anfrage.Pfad.EndsWith("/teilaufgaben/entfernen", StringComparison.Ordinal))
        .Select(anfrage => anfrage.Koerper).ToArray();

    public IReadOnlyList<string> Sammeladressen() => _adressen
        .Where(adresse => adresse.StartsWith("DELETE ", StringComparison.Ordinal) || adresse.Contains("/teilaufgaben/entfernen", StringComparison.Ordinal)).ToArray();
}
