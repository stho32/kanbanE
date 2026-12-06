using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Sendemaske
{
    internal async Task PruefeWeiterenSendewegAsync(string name, string absenden)
    {
        var weg = WeitereWege.Single(weg => weg.Sendeweg.Name == name);
        await OhneSchreibenNachFehlgeschlagenemLadenAsync(weg, async () =>
        {
            await PruefeAnfrageAsync(weg.Sendeweg, absenden, 500, () => VersucheWeitereNebenbedienungAsync(weg.Sendeweg));
            await PruefeWeiteresFehlerzielAsync(weg);
            await Expect(seite.Locator(weg.Fehlerfokus)).ToBeFocusedAsync();
        });
    }

    // Scheitert das vorgeschaltete Lesen, darf nie ein Schreiben (PUT) folgen: der Entwurf bleibt stehen, der Stand wurde nicht gesehen.
    private async Task OhneSchreibenNachFehlgeschlagenemLadenAsync(WeitererWeg weg, Func<Task> lauf)
    {
        if (!weg.Sendeweg.Name.EndsWith(LadenZusatz, StringComparison.Ordinal))
        {
            await lauf();
            return;
        }
        var schreibversuche = 0;
        EventHandler<IRequest> zaehle = (_, anfrage) =>
        {
            if (anfrage.Method == "PUT" && new Uri(anfrage.Url).AbsolutePath == weg.Sendeweg.Pfad)
            {
                Interlocked.Increment(ref schreibversuche);
            }
        };
        seite.Request += zaehle;
        try
        {
            await lauf();
            await Task.Delay(600);
            Assert.That(Volatile.Read(ref schreibversuche), Is.Zero, "Nach einem fehlgeschlagenen Lesen geht kein PUT hinaus.");
        }
        finally
        {
            seite.Request -= zaehle;
        }
    }

    internal async Task PruefeVerlassenDesInfoeditorsAsync(string name, string tabtaste)
    {
        var weg = WeitereWege.Single(weg => weg.Sendeweg.Name == name);
        IElementHandle? fokusziel = null;
        try
        {
            await OhneSchreibenNachFehlgeschlagenemLadenAsync(weg, async () =>
            {
                await PruefeAnfrageAsync(weg.Sendeweg, Klick, 500,
                    async () => fokusziel = await VerlasseEditorMitTabAsync(tabtaste),
                    () => PruefeFokuszielAsync(fokusziel));
                await PruefeWeiteresFehlerzielAsync(weg);
                await PruefeFokuszielAsync(fokusziel);
            });
        }
        finally
        {
            if (fokusziel is not null)
            {
                await fokusziel.DisposeAsync();
            }
        }
    }

    // Genau eine Taste: gesperrte Knöpfe und das gesperrte Feld dürfen keine Station der Tab-Reihenfolge bleiben.
    private async Task<IElementHandle> VerlasseEditorMitTabAsync(string tabtaste)
    {
        await seite.Keyboard.PressAsync(tabtaste);
        var fokusIstAufBody = await seite.EvaluateAsync<bool>("() => document.activeElement === document.body");
        Assert.That(fokusIstAufBody, Is.False, $"Info-Editor: {tabtaste} darf den Fokus nicht auf BODY setzen.");
        var fokusIstImEditor = await seite.Locator(Infoeditor).EvaluateAsync<bool>("editor => editor.contains(document.activeElement)");
        Assert.That(fokusIstImEditor, Is.False, $"Info-Editor: ein einziges {tabtaste} muss den Editor verlassen.");
        return await seite.Locator(":focus").ElementHandleAsync();
    }

    private static async Task PruefeFokuszielAsync(IElementHandle? ziel)
    {
        if (ziel is null)
        {
            throw new AssertionException("Der Fokus hat den Info-Editor nicht verlassen.");
        }
        var fokusBliebDraussen = await ziel.EvaluateAsync<bool>("ziel => ziel === document.activeElement");
        Assert.That(fokusBliebDraussen, Is.True, "Kein Fokusraub nach dem Verlassen des Info-Editors");
    }

    private async Task PruefeWeiteresFehlerzielAsync(WeitererWeg weg)
    {
        var meldung = seite.Locator(weg.Fehlermeldung);
        var bereich = seite.Locator(weg.Sendeweg.Dialog);
        await Expect(bereich).ToHaveAttributeAsync("aria-busy", "false");
        await Expect(meldung).ToBeVisibleAsync();
        await Expect(meldung).ToHaveAttributeAsync("role", "alert");
        var wartetAufZeilenfehler = weg.Sendeweg.Dialog == "#rechte-selbst-dialog";
        if (wartetAufZeilenfehler)
        {
            await Expect(bereich).ToBeHiddenAsync();
            return;
        }
        if (weg.Sendeweg.TabVerlaesstErlaubt)
        {
            var text = "Der Text konnte nicht gespeichert werden.";
            if (weg.Sendeweg.Methode == "GET")
            {
                text = "Der neue Text konnte nicht geladen werden.";
            }
            await Expect(meldung).ToContainTextAsync(text);
        }
    }

    private async Task VersucheWeitereNebenbedienungAsync(Weg weg)
    {
        switch (weg.Dialog)
        {
            case "#einrichtung":
            case "#anmeldung":
                await PruefePasswortbedienungAsync(weg.Dialog);
                break;
            case "#ablage-formular":
                await VersucheZuTippenAsync("#ablagepfad");
                break;
            case "#ablageordner-formular":
                await VersucheAbzubrechenAsync(weg, "#ablageordner-abbrechen");
                await VersucheZuTippenAsync(Pfadfeld);
                break;
            case Infoeditor:
                await VersucheAbzubrechenAsync(weg, "#info-abbrechen");
                await VersucheZuTippenAsync("#info-feld");
                await VersucheEscapeAsync(weg);
                break;
            case "#rechte-selbst-dialog":
                await VersucheAbzubrechenAsync(weg, "#rechte-selbst-abbrechen");
                await VersucheEscapeAsync(weg);
                break;
        }
    }

    private async Task PruefePasswortbedienungAsync(string formular)
    {
        var felder = seite.Locator($"{formular} input");
        var schreibgeschuetzt = await felder.EvaluateAllAsync<bool>("felder => felder.length > 0 && felder.every(feld => feld.readOnly)");
        Assert.That(schreibgeschuetzt, Is.True, "Alle Felder des Formulars bleiben schreibgeschützt.");
        await KlickeTrotzSperreAsync($"{formular} .btn-sicht:visible >> nth=0");
        var zeigtPasswort = await felder.EvaluateAllAsync<bool>("felder => felder.some(feld => feld.autocomplete.includes('password') && feld.type === 'text')");
        Assert.That(zeigtPasswort, Is.False, "Auch die Passwortanzeige bleibt gesperrt.");
    }

    private async Task VersucheAbzubrechenAsync(Weg weg, string abbrechen)
    {
        await KlickeTrotzSperreAsync(abbrechen);
        await Expect(seite.Locator(weg.Dialog)).ToBeVisibleAsync(new() { Timeout = KurzeAttributpruefungMs });
    }

    private async Task VersucheEscapeAsync(Weg weg)
    {
        await seite.Keyboard.PressAsync("Escape");
        await Expect(seite.Locator(weg.Dialog)).ToBeVisibleAsync(new() { Timeout = KurzeAttributpruefungMs });
    }

    private async Task VersucheZuTippenAsync(string selektor)
    {
        await using var fokusVorher = await seite.Locator(":focus").ElementHandleAsync();
        var feld = seite.Locator(selektor);
        var wert = await feld.InputValueAsync();
        await feld.PressAsync("End");
        await seite.Keyboard.InsertTextAsync("x");
        Assert.That(await feld.InputValueAsync(), Is.EqualTo(wert), "Auch im fokussierten Feld bleibt die Eingabe unverändert.");
        await fokusVorher.FocusAsync();
    }
}
