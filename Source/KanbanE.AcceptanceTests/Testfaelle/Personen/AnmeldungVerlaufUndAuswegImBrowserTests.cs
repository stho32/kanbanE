using KanbanE.AcceptanceTests.Testsprache.Personen;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// B0680 (R00059 US-1 und US-3, Artboards D0015 und D0004, Angriffsmatrix I0206 H4, O7): der Verlauf über die Zeilenaktion nennt „Anmeldung eingerichtet“,
// und der Ausweg im Dialog „+ Benutzer“ steht nur bei `benutzer.kuerzel-vergeben`, für jedes vergebene Kürzel gleich.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AnmeldungVerlaufUndAuswegImBrowserTests
{
    [Test]
    public async Task H4_O7_Wenn_pk_eingerichtet_ist_dann_nennt_der_Verlauf_die_Einrichtung_und_der_Ausweg_steht_nur_bei_einem_vergebenen_Kuerzel_von_Benutzer_anlegen()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        Assert.That((await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin)).Status, Is.EqualTo(201));
        await using var browser = await welt.ImBrowserAsync(true);
        var maske = browser.Benutzer;

        await maske.OeffneVerlaufAsync("pk");

        await Expect(maske.Verlaufstitel).ToHaveTextAsync("Verlauf · Paula Koch (pk)");
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1);
        var zeilen = await maske.VerlaufszeilentexteAsync();
        Assert.That(zeilen.Single(), Does.EndWith("Anmeldung eingerichtet | Superadmin (sa)"));
        await maske.DrueckeAsync("Escape");

        const string satz = "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.";
        const string ausweg = "Gehört das Kürzel einem Menschen ohne Anmeldung, richte die Anmeldung in seiner Zeile mit „Anmeldung einrichten“ ein.";
        var personen = browser.Personen;
        foreach (var kuerzel in new[] { "qa", "entw", "jb", "hk" })
        {
            await personen.OeffneAnlegenAsync();
            await personen.Art("Mensch mit Anmeldung").CheckAsync();
            await personen.Feld("kuerzel").FillAsync(kuerzel);
            await personen.Feld("name").FillAsync("Neu Person");
            await personen.Feld("anmeldename").FillAsync("neuname" + kuerzel);
            await personen.Feld("passwort").FillAsync(AnmeldungEinrichten.Erstpasswort);
            await personen.KlickeAnlegenAsync();
            await Expect(personen.Feldfehler("kuerzel")).ToHaveTextAsync($"{satz} {ausweg}");
            await browser.Benutzer.Abbrechenknopf.ClickAsync();
            await Expect(personen.Dialog).ToBeHiddenAsync();
        }

        await personen.OeffneAnlegenAsync();
        await personen.Art("Mensch ohne Anmeldung").CheckAsync();
        await personen.Feld("kuerzel").FillAsync("qa");
        await personen.Feld("name").FillAsync("Neu Person");
        await personen.KlickeAnlegenAsync();
        await Expect(personen.Feldfehler("kuerzel")).ToHaveTextAsync(satz);
        await browser.Benutzer.Abbrechenknopf.ClickAsync();
        await Expect(personen.Dialog).ToBeHiddenAsync();

        await personen.OeffneAnlegenAsync();
        await personen.Art("Mensch mit Anmeldung").CheckAsync();
        await personen.Feld("kuerzel").FillAsync("neu1");
        await personen.Feld("name").FillAsync("Neu Person");
        await personen.Feld("anmeldename").FillAsync("jb");
        await personen.Feld("passwort").FillAsync(AnmeldungEinrichten.Erstpasswort);
        await personen.KlickeAnlegenAsync();
        await Expect(personen.Feldfehler("anmeldename")).ToHaveTextAsync("Dieser Anmeldename ist bereits vergeben. Auch gelöschte Anmeldenamen bleiben vergeben.");
        await Expect(personen.Feldfehler("kuerzel")).ToBeHiddenAsync();
    }
}
