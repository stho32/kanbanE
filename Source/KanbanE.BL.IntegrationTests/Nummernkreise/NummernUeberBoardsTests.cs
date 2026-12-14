using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.IntegrationTests.Nummernkreise;

// B0981 (R00100 K1, K4; ADR-0061 Entscheidung 2, 3; Angriffsmatrix I0025 W1, W2, W7): Nummern sind über alle Boards eines Kreises fortlaufend, nie doppelt und
// ändern sich beim Umstellen nie; der Zähler wird je Aufgabe genau einmal gezogen.
[TestFixture]
public sealed class NummernUeberBoardsTests
{
    [Test]
    public async Task Wenn_einkauf_mit_drei_Aufgaben_umgestellt_und_zurueckgestellt_wird_dann_bleiben_die_Nummern_und_der_Zaehler_laeuft_weiter()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        for (var index = 0; index < 3; index++)
        {
            await welt.LegeAufgabeAnAsync("einkauf");
        }

        await welt.StelleUmAsync("einkauf", "NUM");
        var vierte = await welt.LegeAufgabeAnAsync("einkauf");
        await welt.StelleUmAsync("einkauf", "eigen");
        var fuenfte = await welt.LegeAufgabeAnAsync("einkauf");

        Assert.That(vierte.Aufgabennummer.Anzeige, Is.EqualTo("NUM-1"));
        Assert.That(fuenfte.Aufgabennummer.Anzeige, Is.EqualTo("einkauf#4"));
        Assert.That(((string)(await welt.AnzeigenAsync())!).Split(',').Order(StringComparer.Ordinal),
            Is.EqualTo(new[] { "NUM-1", "einkauf#1", "einkauf#2", "einkauf#3", "einkauf#4" }), "die drei alten Nummern bleiben, nichts doppelt");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT COUNT(*) - COUNT(DISTINCT CONCAT(NummernkreisId, ':', Nummer)) FROM dbo.Aufgabe;"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_zwei_Boards_auf_NUM_stehen_dann_zaehlen_sie_gemeinsam_NUM_1_NUM_2()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeBoardAnAsync("Vertrieb");
        await welt.LegeKreisAnAsync("NUM");
        await welt.LegeAufgabeAnAsync("einkauf");
        await welt.LegeAufgabeAnAsync("einkauf");
        await welt.StelleUmAsync("einkauf", "NUM");
        await welt.StelleUmAsync("vertrieb", "NUM");

        var erste = await welt.LegeAufgabeAnAsync("einkauf");
        var zweite = await welt.LegeAufgabeAnAsync("vertrieb");

        Assert.That((erste.Aufgabennummer.Anzeige, zweite.Aufgabennummer.Anzeige), Is.EqualTo(("NUM-1", "NUM-2")));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(Kennung, ':', Letzte), ',') WITHIN GROUP (ORDER BY Kennung) FROM dbo.Nummernkreis;"),
            Is.EqualTo("einkauf:2,NUM:2,vertrieb:0"), "Zähler NUM 0 → 1 → 2, einkauf bleibt 2");
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_auch_auf_einem_zweiten_Board_liegt_dann_behaelt_sie_ihre_Nummer_nach_dem_Umstellen_dieses_Boards()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        var einkauf = await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeBoardAnAsync("Vertrieb");
        await welt.LegeKreisAnAsync("NUM");
        var aufgabe = await welt.LegeAufgabeAnAsync("vertrieb");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 VALUES ({einkauf.Id}, {einkauf.Spalten.Abschlussspalte.Id}, 5, '{aufgabe.Id}');
            """);

        await welt.StelleUmAsync("vertrieb", "NUM");
        var weitere = await welt.LegeAufgabeAnAsync("vertrieb");

        var gelesen = await new AufgabeLesen(welt.Verbindung, TimeProvider.System).AusfuehrenAsync(welt.Sa, aufgabe.Id.ToString());
        Assert.That(((Aufgabenleseergebnis.AufgabeGelesen)gelesen).Aufgabe.Kopf.Nummer, Is.EqualTo(new Aufgabennummer(Nummernkreisart.Eigen, "vertrieb", 1)));
        Assert.That(weitere.Aufgabennummer.Anzeige, Is.EqualTo("NUM-1"));
    }

    [Test]
    public async Task Wenn_50_Aufgaben_gleichzeitig_auf_5_Boards_von_NUM_angelegt_und_jede_zehnte_zurueckgerollt_wird_dann_tragen_die_45_NUM_1_bis_NUM_45_mit_je_einem_Zaehlerschritt()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        var slugs = new List<string>();
        await welt.LegeKreisAnAsync("NUM");
        for (var index = 1; index <= 5; index++)
        {
            var board = await welt.LegeBoardAnAsync($"Board {index}");
            slugs.Add(board.Slug);
            await welt.StelleUmAsync(board.Slug, "NUM");
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, "CREATE TABLE dbo.ZaehlerProbe (Nr INT IDENTITY(1, 1) NOT NULL PRIMARY KEY);");
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_ZaehlerProbe ON dbo.Nummernkreis AFTER UPDATE
            AS
            BEGIN
                SET NOCOUNT ON;
                INSERT INTO dbo.ZaehlerProbe DEFAULT VALUES;
            END;
            """);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_ScheitertNachDerNummer ON dbo.Aufgabe AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE Titel LIKE N'scheitert%')
                BEGIN
                    THROW 50094, N'Haken', 1;
                END;
            END;
            """);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = Enumerable.Range(0, 50).Select(index => LegeNachStartAnAsync(start.Task, welt, slugs[index % 5], index % 10 == 9 ? $"scheitert {index}" : $"aufgabe {index}")).ToArray();

        start.SetResult();
        var ausgaenge = await Task.WhenAll(versuche);

        var gelungene = ausgaenge.Where(ausgang => ausgang.Fehlernummer is null).Select(ausgang => ausgang.Anzeige!).ToArray();
        Assert.That(ausgaenge.Where(ausgang => ausgang.Fehlernummer is not null).Select(ausgang => ausgang.Fehlernummer), Is.EqualTo(Enumerable.Repeat((int?)50094, 5)), "nur die fünf Haken, keine Verklemmung");
        Assert.That(gelungene.OrderBy(anzeige => int.Parse(anzeige[4..])), Is.EqualTo(Enumerable.Range(1, 45).Select(nummer => $"NUM-{nummer}")));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Letzte FROM dbo.Nummernkreis WHERE Kennung = 'NUM';"), Is.EqualTo(45L));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe;"), Is.EqualTo(45), "genau ein Zählerschritt je Aufgabe; die fünf gescheiterten sind zurückgerollt");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;"), Is.EqualTo(45));
    }

    [Test]
    public async Task Wenn_ein_Board_waehrend_laufender_Anlegungen_umgestellt_wird_dann_stimmen_Anlegeantwort_Lesen_und_Kreis_ueberein_ohne_Doppelnummer()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anlegungen = Enumerable.Range(0, 20).Select(index => LegeNachStartAnAsync(start.Task, welt, "einkauf", $"aufgabe {index}")).ToList();
        var umstellungen = new[] { StelleNachStartUmAsync(start.Task, welt, "NUM"), StelleNachStartUmAsync(start.Task, welt, "eigen"), StelleNachStartUmAsync(start.Task, welt, "NUM") };

        start.SetResult();
        var ausgaenge = await Task.WhenAll(anlegungen);
        await Task.WhenAll(umstellungen);

        Assert.That(ausgaenge.Select(ausgang => ausgang.Fehlernummer), Is.All.Null, "kein 5xx");
        var gelesen = ((string)(await welt.AnzeigenAsync())!).Split(',').Order().ToArray();
        Assert.That(gelesen.Distinct().Count(), Is.EqualTo(20), "(Kreis, Nummer) eindeutig");
        Assert.That(ausgaenge.Select(ausgang => ausgang.Anzeige).Order(), Is.EqualTo(gelesen), "Anzeige der Anlegeantwort gleich Anzeige beim Lesen");
        var nummernNUM = gelesen.Where(anzeige => anzeige.StartsWith("NUM-", StringComparison.Ordinal)).Select(anzeige => int.Parse(anzeige[4..])).Order().ToArray();
        Assert.That(nummernNUM, Is.EqualTo(Enumerable.Range(1, nummernNUM.Length)), "je Kreis lückenlos");
    }

    private static async Task<Anlageausgang> LegeNachStartAnAsync(Task start, Nummernkreiswelt welt, string slug, string titel)
    {
        await start;
        try
        {
            var aufgabe = await welt.LegeAufgabeAnAsync(slug, titel);
            return new Anlageausgang(aufgabe.Aufgabennummer.Anzeige, null);
        }
        catch (Microsoft.Data.SqlClient.SqlException fehler)
        {
            return new Anlageausgang(null, fehler.Number);
        }
    }

    private static async Task StelleNachStartUmAsync(Task start, Nummernkreiswelt welt, string kreis)
    {
        await start;
        await welt.StelleUmAsync("einkauf", kreis);
    }

    private sealed record Anlageausgang(string? Anzeige, int? Fehlernummer);
}
