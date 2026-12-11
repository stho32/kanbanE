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

    // R00095: dazu die drei Boards — „Altsystem“ und „Archiv <b>2019</b>“ mit `al` als einziger Administratorin, „Entwicklung“ mit `al` und `mi` —, bevor der Superadmin
    // `al` löscht. Verwaist sind danach „Altsystem“ und das Archiv; „Entwicklung“ verwaltet `mi` weiter.
    public static Task<Personenverzeichnis> GegebenMitVerwaistenBoardsAsync(string? logStufe = null) => GegebenAsync(logStufe, mitBoardsVonAl: true);

    // Dazu weitere Boards von `al` mit beliebigen Titeln (Fremdtext), verwaist wie „Altsystem“.
    public static Task<Personenverzeichnis> GegebenMitVerwaistenBoardsMitTitelnAsync(params string[] weitereTitel) =>
        GegebenAsync(null, mitBoardsVonAl: true, weitereTitelVonAl: weitereTitel);

    // `al` mit den Boards, aber noch nicht gelöscht: der Test löscht sie über die Seite und sieht die Meldung des Löschens.
    public static Task<Personenverzeichnis> GegebenMitBoardsVonAlVorDemLoeschenAsync() => GegebenAsync(null, mitBoardsVonAl: true, alLoeschen: false);

    public static async Task<Personenverzeichnis> GegebenMitGleichnamigenBoardsVonAlVorDemLoeschenAsync()
    {
        var verzeichnis = await GegebenAsync(null, mitBoardsVonAl: true, weitereTitelVonAl: ["Test"], alLoeschen: false);
        try
        {
            var api = new BoardApi(verzeichnis.Instanz);
            foreach (var titel in new[] { Personenverzeichnis.Altsystem, Personenverzeichnis.Archiv })
            {
                var slug = verzeichnis.BoardKurznamen[titel];
                var antwort = await api.SetzeTitelAsync(slug, verzeichnis.CookieDesSuperadmins, """{"titel":"Bau"}""");
                BoardApi.PruefeTitelantwort(antwort, slug, "Bau");
            }
            return verzeichnis;
        }
        catch
        {
            await verzeichnis.DisposeAsync();
            throw;
        }
    }

    public static async Task<Personenverzeichnis> GegebenAsync(string? logStufe = null, bool mitBoardsVonAl = false, string[]? weitereTitelVonAl = null, bool alLoeschen = true)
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
            if (mitBoardsVonAl)
            {
                await verzeichnis.GegebenDieBoardsVonAlAsync(weitereTitelVonAl ?? []);
            }

            if (alLoeschen)
            {
                var geloescht = await verzeichnis.Instanz.SendeAsync(BenutzerverwaltungApi.Loeschen("al", verzeichnis.CookieDesSuperadmins));
                Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
            }

            return verzeichnis;
        }
        catch
        {
            await verzeichnis.DisposeAsync();
            throw;
        }
    }
}
