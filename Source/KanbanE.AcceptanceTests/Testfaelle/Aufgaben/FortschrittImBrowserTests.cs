using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class FortschrittImBrowserTests
{
    [Test]
    public async Task Wenn_der_Agent_meldet_und_entfernt_dann_folgt_die_Karte_ohne_Neuladen()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.GegebenMiImBrowserAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Fortschritt.KarteTraegtKeinenFortschrittAsync(welt.Login);
        var lesungen = mi.LiveKarte.ZaehleAufgabenlesungen(welt.Login);
        await mi.Fortschritt.StelleDieUhrVorAsync(TimeSpan.FromHours(3.1));

        var gesetzt = await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":75,"kurzstatus":"Teste Abschnitt 3"}""", key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(gesetzt);
        await mi.Fortschritt.KarteZeigtFortschrittAsync(welt.Login, 75, "Teste Abschnitt 3");
        await mi.Fortschritt.KarteZeigtAlterAsync(welt.Login, "vor 3 Std.");
        foreach (var thema in new[] { ColorScheme.Light, ColorScheme.Dark })
        {
            await mi.EmuliereFarbschemaAsync(thema);
            var kontraste = await mi.Feldkontrast.MesseDenKartenfortschrittAsync(welt.Login);
            Assert.That(kontraste[0], Is.GreaterThanOrEqualTo(3), $"Balken: {thema}");
            Assert.That(kontraste[1], Is.GreaterThanOrEqualTo(4.5), $"Kurzstatus: {thema}");
        }

        var nurText = await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"kurzstatus":"Warte auf Review"}""", key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(nurText);
        await mi.Fortschritt.KarteZeigtFortschrittAsync(welt.Login, null, "Warte auf Review");
        const string alsText = """<img src=x alt="Probe">""";
        var fremdtext = await welt.WennFortschrittGesetztWirdAsync(welt.Login,
            JsonSerializer.Serialize(new { prozent = 0, kurzstatus = alsText }), key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(fremdtext);
        await mi.Fortschritt.KarteZeigtFortschrittAsync(welt.Login, 0, alsText);
        await mi.Fortschritt.KarteHaeltZweiZeilenEinAsync(welt.Login);
        var langerText = new string('W', 120);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(await welt.WennFortschrittGesetztWirdAsync(welt.Login,
            JsonSerializer.Serialize(new { kurzstatus = langerText }), key: agent));
        foreach (var breite in new[] { 360, 320 })
        {
            await mi.LiveKarte.SetzeFenstergroesseAsync(breite, 700);
            await mi.Fortschritt.KarteRendertKurzstatusNurAlsTextAsync(welt.Login, langerText);
            await mi.Fortschritt.KarteHaeltZweiZeilenEinAsync(welt.Login);
        }

        var entfernt = await welt.WennFortschrittEntferntWirdAsync(welt.Login, key: agent);
        Assert.That(entfernt.Status, Is.EqualTo(204));
        await mi.Fortschritt.KarteTraegtKeinenFortschrittAsync(welt.Login);
        Assert.That(lesungen(), Is.Zero);
    }

    [Test]
    public async Task Wenn_auf_der_ersten_Seite_50_Karten_stehen_dann_haben_genau_die_mit_Prozent_einen_Balken()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var karten = await welt.GegebenFuenfzigKartenMitGemischtemFortschrittAsync();
        await using var mi = await welt.GegebenMiImBrowserAsync();
        var spalte = await welt.SpalteAsync("entwicklung", "In Arbeit");

        Assert.That(await mi.LiveKarte.KartenDerSpalteAsync(spalte), Is.EquivalentTo(karten.Keys));
        foreach (var (aufgabe, prozent) in karten)
        {
            if (prozent is int wert)
            {
                await mi.Fortschritt.KarteZeigtProzentAsync(aufgabe, wert);
            }
            else
            {
                await mi.Fortschritt.KarteTraegtKeinenFortschrittAsync(aufgabe);
            }
        }
    }
}
