using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Ablage;

[Category("Browser")]
public sealed class AblageordnerImBrowserTests
{
    [Test]
    public async Task EinNeuerBrowserFuehrtNachDerAnmeldungZumOrdnerUndDanachInDenBetrieb()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);
        var ordner = einrichtung.Instanz.NeuerAblageordner();
        await using var browser = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await browser.OeffneAsync();
        await browser.MeldeSuperadminAnAsync(SuperadminFestlegen.Beispielpasswort);

        await browser.WarteAufZustandAsync("ablage");
        var fehlt = Path.Combine(ordner, "fehlt");
        await browser.SendeAblageordnerAsync(fehlt);
        await browser.WarteAufAblagemeldungAsync("Nicht vorhanden: Diesen Ordner gibt es auf dem Server nicht. Lege ihn vorher an.");
        Assert.That(await browser.AblageeingabeAsync(), Is.EqualTo(fehlt));
        Assert.That(await browser.FokussiertesElementAsync(), Is.EqualTo("Ablageordner"));

        await browser.SendeAblageordnerAsync(ordner);
        await browser.WarteAufZustandAsync("ablage-erledigt");
        await browser.OeffneKontoAsync();
        Assert.That(await browser.SichtbarerTextAsync(), Does.Contain("Anzeige"));
        Assert.That(await browser.SichtbarerTextAsync(), Does.Contain($"Ablageordner festgelegt: {ordner}").And.Contain("Die Instanz läuft"));
        await browser.NeuLadenAsync();
        Assert.That(await browser.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(await browser.SichtbarerTextAsync(), Does.Not.Contain("Speichern und loslegen"));
    }

    [Test]
    public async Task BestandsbenutzerKannSichAbmeldenAberKeinenOrdnerFestlegen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);
        await einrichtung.LegeBestandsbenutzerAnAsync();
        await using var browser = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await browser.OeffneAsync();
        await browser.MeldeAnAsync("mi", AnmeldenUndAbmelden.PasswortVonMi);
        await browser.WarteAufZustandAsync("ablage");
        await browser.WarteAufAblagemeldungAsync("Nur der Superadmin legt den Ablageordner fest. Melde dich als superadmin an, um die Einrichtung abzuschließen.");

        await browser.OeffneKontoAsync();
        Assert.That(await browser.FokussiertesElementAsync(), Is.EqualTo("Abmelden"));
        Assert.That(await browser.SichtbarerTextAsync(), Does.Not.Contain("Anzeige"));
        await browser.MeldeAbAsync();
        await browser.WarteAufZustandAsync("abgemeldet");
        await browser.MeldeSuperadminAnAsync(SuperadminFestlegen.Beispielpasswort);
        await browser.WarteAufZustandAsync("ablage");
        Assert.That(await browser.FokussiertesElementAsync(), Is.EqualTo("Ablageordner"));
    }
}
