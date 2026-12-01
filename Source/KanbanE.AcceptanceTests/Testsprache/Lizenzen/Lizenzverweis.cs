using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Lizenzen;

internal static class Lizenzverweis
{
    public static async Task DannBleibtDieEinrichtungOffenAsync(Testinstanz instanz)
    {
        await using var seite = await instanz.StarteAnmeldeseiteAsync();
        await seite.OeffneAsync("/");

        await PruefeVerweisAsync(seite, "leer");
    }

    public static async Task DannBleibtDieAnmeldungOffenAsync(AnmeldenUndAbmelden anmeldung)
    {
        await using var seite = await anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/");
        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        await seite.MeldeAbAsync();

        await PruefeVerweisAsync(seite, "abgemeldet");
    }

    public static async Task DannBleibtEntwicklungOffenAsync(AnmeldenUndAbmelden anmeldung)
    {
        await using var seite = await anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/");
        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        await seite.OeffneAsync("#/board/entwicklung");
        await seite.WarteAufBoardtitelFuerLizenzprobeAsync("Entwicklung");

        await PruefeVerweisAsync(seite, "angemeldet");
        await seite.WarteAufBoardtitelFuerLizenzprobeAsync("Entwicklung");
    }

    private static async Task PruefeVerweisAsync(Anmeldeseite seite, string zustand)
    {
        var adresse = seite.Adresse;
        Assert.That(await seite.ZustandAsync(), Is.EqualTo(zustand));

        await seite.OeffneLizenzenPerTastaturAsync();

        Assert.That(seite.Adresse, Is.EqualTo(adresse));
        Assert.That(await seite.ZustandAsync(), Is.EqualTo(zustand));
    }
}
