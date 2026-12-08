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
    public async Task Wenn_der_Agent_bei_offenem_Beschreibungsentwurf_meldet_dann_bleibt_der_Entwurf_speicherbar()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var browserdialoge = mi.Fortschritt.BeobachteBrowserdialoge();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        await mi.Beschreibung.WaehleDenStiftAsync();
        await mi.Beschreibung.FuegeEinAsync("Neuer Ansatz");

        var gesetzt = await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":75}""", key: agent);
        AufgabeLesen.DannLiefertDieAntwortFortschritt(gesetzt);
        await mi.Fortschritt.FensterZeigtProzentAsync(75);
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo("Neuer Ansatz"));
        await mi.Beschreibung.ZeigtStandAsync(1);
        await mi.Fortschritt.KeinHinweisAufFremdeAenderungAsync();
        await mi.Beschreibung.KlickeAsync("Speichern");
        await mi.Beschreibung.ZeigtStandAsync(2);
        Assert.That(await mi.Beschreibung.LesetextAsync(), Does.Contain("Neuer Ansatz"));
        await mi.Beschreibung.WaehleDenStiftAsync();
        await mi.Beschreibung.HaengeAnAsync(" bleibt");
        await welt.WennDerSuperadminDieFelderSetztAsync(welt.Login, new { titel = "Anderer Titel" });
        await mi.Beschreibung.ZeigtStatusAsync("Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.");
        Assert.That(browserdialoge(), Is.Zero);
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

    [Test]
    public async Task Wenn_fuenfzig_Weckrufe_waehrend_einer_Lesung_eintreffen_dann_haben_Karte_und_Fenster_nur_eine_Folgelesung()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.WennMiDasFensterOeffnetAsync(welt.Login);
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Fortschritt.FensterZeigtKeinenFortschrittAsync();
        await mi.Fortschritt.BeginneZuSetzenAsync();
        await mi.Fortschritt.GibEinAsync("60", "Entwurf");
        var fensterlesung = await mi.Fortschritt.HalteFensterlesungenAnAsync(welt.Login);
        var spaltenlesung = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        var leseSpalte = mi.LiveKarte.ZaehleLesungen();
        try
        {
            AufgabeLesen.DannLiefertDieAntwortFortschritt(
                await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":41}""", key: agent));
            await fensterlesung.WarteAufAsync(1);
            await spaltenlesung.WarteAufAsync(1);
            AufgabeLesen.DannLiefertDieAntwortFortschritt(
                await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":91}""", key: agent));
            await mi.Fortschritt.SendeFortschrittswelleAsync(welt.Login, 50);
            Assert.That(fensterlesung.Lesungen, Is.EqualTo(1));
            Assert.That(leseSpalte(), Has.Length.EqualTo(1));

            fensterlesung.Gib();
            await spaltenlesung.GibFreiAsync(0);
            await fensterlesung.WarteAufAsync(1);
            await spaltenlesung.WarteAufAsync(2);
            fensterlesung.Gib();
            await spaltenlesung.GibFreiAsync(1);
            await mi.Fortschritt.FensterZeigtProzentAsync(91);
            Assert.That(fensterlesung.Lesungen, Is.EqualTo(2));
            Assert.That(leseSpalte(), Has.Length.EqualTo(2));
            await mi.Fortschritt.FensterZeigtEntwurfAsync("60", "Entwurf");
            await mi.Fortschritt.SendeFortschrittswelleAsync(welt.Gehalt, 1);
            await mi.WarteEinenZeichenschrittAsync();
            Assert.That(fensterlesung.Lesungen, Is.EqualTo(2));
            Assert.That(leseSpalte(), Has.Length.EqualTo(2), "keine Lesung für eine nicht gezeigte Aufgabe");
            await mi.Aufgabenfenster.KlickeSchliessenAsync();
            await mi.Fortschritt.KarteZeigtProzentAsync(welt.Login, 91);
        }
        finally
        {
            spaltenlesung.GibAllesFrei();
            fensterlesung.LasseAbJetztDurch();
        }
    }

    [Test]
    public async Task Wenn_Fortschritt_waehrend_der_Erstlesung_eintrifft_dann_gewinnt_der_nachgelesene_Stand()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await welt.GegebenMiImBrowserAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var lesung = await mi.Fortschritt.HalteFensterlesungenAnAsync(welt.Login);
        try
        {
            await mi.Boardsicht.OeffneKarteAsync(welt.Login);
            await lesung.WarteAufAsync(1);
            AufgabeLesen.DannLiefertDieAntwortFortschritt(
                await welt.WennFortschrittGesetztWirdAsync(welt.Login, """{"prozent":75}""", key: agent));
            await mi.Fortschritt.KarteUnterDemFensterZeigtProzentAsync(welt.Login, 75);
            Assert.That(lesung.Lesungen, Is.EqualTo(1), "keine konkurrierende Lesung vor der Erstzeichnung");
            lesung.Gib();
            await lesung.WarteAufAsync(1);
            lesung.Gib();
            await mi.Fortschritt.FensterZeigtProzentAsync(75);
            Assert.That(lesung.Lesungen, Is.EqualTo(2));
        }
        finally
        {
            lesung.LasseAbJetztDurch();
        }
    }
}
