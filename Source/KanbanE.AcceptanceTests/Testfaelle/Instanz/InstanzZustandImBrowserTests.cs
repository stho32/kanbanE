using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Instanz;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Instanz;

// Browser nur für Browser-Eigenes (R00097): die Oberfläche bricht nicht an den neuen Werten von GET /api/instanz.
[Category("Browser")]
public sealed class InstanzZustandImBrowserTests
{
    [Test]
    public async Task Wenn_die_ablage_fehler_meldet_dann_bleiben_anmeldeseite_und_seitenkopf_benutzbar()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        Directory.Delete(zustand.OrdnerA!);
        await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "fehler"), "Ablage fehler");

        await using var seite = await MeldeAnAsync(zustand);

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("superadmin"));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [TestCase("""{"adresse":"https://127.0.0.1:1","version":"0.1.0","einrichtung":"unbekannt","datenbank":"fehler","ablage":"fehler"}""")]
    [TestCase("""{"adresse":"https://127.0.0.1:1","version":"0.1.0","einrichtung":"abgeschlossen","datenbank":"fehler","ablage":"fehler"}""")]
    public async Task Wenn_die_einrichtung_unbekannt_und_die_datenbank_fehler_meldet_dann_bleiben_anmeldeseite_und_seitenkopf_benutzbar(string antwort)
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();

        await using var seite = await MeldeAnAsync(zustand, antwort);

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("superadmin"));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    private static async Task<Anmeldeseite> MeldeAnAsync(Instanzzustand zustand, string? instanzantwort = null)
    {
        var seite = await zustand.Instanz.StarteAnmeldeseiteAsync(new Darstellung(false, false));
        try
        {
            if (instanzantwort is not null)
            {
                await seite.AntworteAufInstanzMitAsync(instanzantwort);
            }

            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }
}
