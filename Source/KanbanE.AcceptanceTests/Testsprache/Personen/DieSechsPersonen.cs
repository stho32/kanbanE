using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

// „Die sechs Personen“ aus R00093: `sa` Superadmin, `mi` Mira Imhof, `jb` Jonas Bauer (muss sein Passwort ändern), `pk` Paula Koch ohne Anmeldung,
// `entw` Entwickler als Agent und `al` Alma Lind, deren Benutzer der Superadmin gelöscht hat (die Person ist dadurch stillgelegt).
// Die Anmeldenamen `jbauer` und `alind` stecken in keinem Namen und Kürzel — nur so beweist eine Suche nach ihnen etwas.
internal static class DieSechsPersonen
{
    // Dazu zwei weitere stillgelegte Personen ohne Benutzer, ein Agent und ein Mensch: sie dürfen nur unter „Stillgelegte“ stehen (8 = 3 + 1 + 1 + 3).
    public static async Task<Personenverzeichnis> GegebenMitZweiStillgelegtenAsync()
    {
        var verzeichnis = await GegebenAsync();
        try
        {
            await verzeichnis.GegebenDiePersonenUeberDieAnwendungAsync(new("agalt", "Alter Agent", "agent"), new("pkalt", "Paul Alt", "human"));
            await verzeichnis.GegebenStillgelegtAsync("agalt");
            await verzeichnis.GegebenStillgelegtAsync("pkalt");
            return verzeichnis;
        }
        catch
        {
            await verzeichnis.DisposeAsync();
            throw;
        }
    }

    public static async Task<Personenverzeichnis> GegebenAsync(string? logStufe = null)
    {
        var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync(logStufe);
        try
        {
            var api = new PersonenApi(verzeichnis.Instanz, verzeichnis.CookieDesSuperadmins);
            PersonenApi.PruefeBenutzerAngelegt(await api.LegeBenutzerAnAsync("jbauer", "jb"));
            PersonenApi.PruefeBenutzerAngelegt(await api.LegeBenutzerAnAsync("alind", "al"));
            await verzeichnis.GegebenDiePersonenUeberDieAnwendungAsync(new("pk", "Paula Koch", "human"), new("entw", "Entwickler", "agent"));
            await verzeichnis.BenenneAsync("jb", "Jonas Bauer");
            await verzeichnis.BenenneAsync("al", "Alma Lind");
            var geloescht = await verzeichnis.Instanz.SendeAsync(BenutzerverwaltungApi.Loeschen("al", verzeichnis.CookieDesSuperadmins));
            Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
            return verzeichnis;
        }
        catch
        {
            await verzeichnis.DisposeAsync();
            throw;
        }
    }
}
