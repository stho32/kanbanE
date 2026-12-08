using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Vorlieben;

// Browserseite der Interaction I0163 (R00099): mehrere Browser mit leerem Speicher für dieselbe Instanz, Messung des ersten Zugs.
internal static class ThemaImBrowser
{
    public const string PasswortVonJb = EigenesPasswort.PasswortVonJb;

    public const string ErstzugMessung = """
        (() => {
          window.__zug = { themaUm: null, ersterZug: null };
          new MutationObserver(() => {
            if (window.__zug.themaUm === null && document.documentElement.hasAttribute('data-theme')) window.__zug.themaUm = performance.now();
          }).observe(document, { attributes: true, subtree: true, attributeFilter: ['data-theme'] });
          new PerformanceObserver(liste => {
            for (const eintrag of liste.getEntries()) if (eintrag.name === 'first-paint' && window.__zug.ersterZug === null) window.__zug.ersterZug = eintrag.startTime;
          }).observe({ type: 'paint', buffered: true });
        })();
        """;

    public static async Task<AnmeldenUndAbmelden> GegebenMiUndJbOhneWahlAsync()
    {
        var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await instanz.LegeBenutzerAnAsync("jb", PasswortVonJb);
        return instanz;
    }

    // Ein neuer Browser mit leerem Speicher, auf der Anmeldeseite.
    public static Task<Anmeldeseite> NeuerBrowserAsync(AnmeldenUndAbmelden instanz, Darstellung? darstellung = null) =>
        instanz.WennEinMenschDieOberflaecheOeffnetAsync("/", darstellung);

    public static async Task<Anmeldeseite> NeuerBrowserAngemeldetAsync(AnmeldenUndAbmelden instanz, string name, string passwort)
    {
        var seite = await NeuerBrowserAsync(instanz);
        await seite.MeldeAnAsync(name, passwort);
        return seite;
    }

    // Wartet bedingt (nie mit fester Pause) bis die Datenbank das Thema nennt: die Sicherung läuft nach der Anzeige.
    public static async Task WarteAufThemaInDerDatenbankAsync(AnmeldenUndAbmelden instanz, string anmeldename, string? wort)
    {
        var ende = DateTime.UtcNow.AddSeconds(15);
        string? gelesen = null;
        while (DateTime.UtcNow < ende)
        {
            var zeilen = await Datenbankleser.LiesTexteAsync(instanz.TestdatenbankVerbindung, $"""
                SELECT v.Thema
                  FROM dbo.Benutzervorliebe v
                  JOIN dbo.Benutzer         b ON b.Id = v.BenutzerId
                 WHERE b.Anmeldename = N'{anmeldename}';
                """);
            gelesen = zeilen.SingleOrDefault();
            if (gelesen == wort)
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"Die Datenbank nannte für {anmeldename} „{gelesen}“ statt „{wort}“.");
    }
}
