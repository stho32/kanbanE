using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Testumgebung;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaJeBenutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0969 (R00099; Angriffsmatrix I0163 A12, H1, K1, K2, L1, L2): was das Protokoll nennt, was kein Ereignis auslöst und was ohne Ausweis nichts verrät.
[TestFixture, Category("Akzeptanz")]
public sealed class ThemaProtokollApiTests
{
    [Test]
    public async Task Ein_gesetztes_Thema_steht_mit_Benutzerkennung_und_Feldname_im_Protokoll_nie_mit_Wert_und_ohne_Ereignis()
    {
        await using var welt = await GegebenMiUndJbAsync("Information");
        var ereignisse = await Datenbankleser.LiesIntAsync(welt.Verbindung, "SELECT (SELECT COUNT(*) FROM dbo.BenutzerEreignis) + (SELECT COUNT(*) FROM dbo.BoardEreignis);");
        var miId = await Datenbankleser.LiesIntAsync(welt.Verbindung, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi';");

        IstSatz(await welt.SetzeAsync(welt.Mi, "dunkel"), "dunkel");
        IstFehler(await welt.PatchAsync(welt.Mi, Koerper("<img src=x onerror=window.__x=1>")), 400, "vorlieben.ungueltig");
        IstFehler(await welt.PatchAsync(null, Koerper("dunkel"), bearer: welt.KeyMi), 403, "anmeldung.sitzung-erforderlich");

        Assert.That(await welt.Instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "vorlieben.gesetzt" || zeile.Roh.Contains("vorlieben.gesetzt"), 15), Is.True,
            "die Zeile vorlieben.gesetzt steht im Protokoll");
        var zeilen = welt.Instanz.Dateiprotokoll().Where(zeile => zeile.Roh.Contains("vorlieben.gesetzt")).ToList();
        Assert.That(zeilen, Is.Not.Empty);
        foreach (var zeile in zeilen)
        {
            Assert.That(zeile.Roh, Does.Contain("\"felder\":\"thema\"").And.Not.Contain("\"dunkel\"").And.Not.Contain("\"hell\""), "Feldname, nie der Wert: " + zeile.Roh);
        }

        Assert.That(zeilen.Count(zeile => zeile.Roh.Contains($"\"benutzer\":{miId},")), Is.EqualTo(1), "genau eine Zeile für den einen gelungenen Aufruf von mi (L5), mit ihrer Kennung (L1)");
        Assert.That(zeilen, Has.Count.EqualTo(2), "dazu die Ausgangswahl von jb, sonst keine: die abgewiesenen Aufrufe schreiben keine Zeile vorlieben.gesetzt (A12)");
        var alles = string.Join("\n", welt.Instanz.RoheDateizeilen().Concat(welt.Instanz.Konsolenausgabe()));
        Assert.That(alles, Does.Not.Contain("onerror"), "L1: kein Fremdtext im Protokoll");
        Assert.That(await Datenbankleser.LiesIntAsync(welt.Verbindung, "SELECT (SELECT COUNT(*) FROM dbo.BenutzerEreignis) + (SELECT COUNT(*) FROM dbo.BoardEreignis);"), Is.EqualTo(ereignisse),
            "L2: kein Ereignis, kein Verlaufseintrag");
    }

    [Test]
    public async Task Ohne_Ausweis_antwortet_das_Lesen_und_das_Setzen_gleich_und_ohne_Hinweis_auf_ein_Thema_auch_bei_schlechtem_Koerper()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await welt.Instanz.WennSichEinClientAbmeldetAsync(welt.MiZweite);
        var cookies = new string?[] { null, "__Host-kanbanE-sitzung=", "__Host-kanbanE-sitzung=erfunden", welt.MiZweite };

        var gelesen = new List<Treiber.Apiantwort>();
        foreach (var cookie in cookies)
        {
            gelesen.Add(await welt.WerAsync(cookie));
        }

        foreach (var antwort in gelesen)
        {
            IstFehler(antwort, 401, "anmeldung.erforderlich");
        }

        Assert.That(gelesen.Select(a => a.Inhalt).Distinct().Count(), Is.EqualTo(1), "H1: byte-gleich");
        Assert.That(gelesen.Select(a => a.Inhalt), Has.None.Contain("vorlieben").And.None.Contain("thema"));
        foreach (var (inhalt, typ) in new (string, string)[] { (KoerperMitLaenge(16385), Json), ("thema=dunkel", "text/plain"), ("{", Json) })
        {
            IstFehler(await welt.PatchAsync(null, inhalt, typ), 401, "anmeldung.erforderlich");
        }
    }
}
