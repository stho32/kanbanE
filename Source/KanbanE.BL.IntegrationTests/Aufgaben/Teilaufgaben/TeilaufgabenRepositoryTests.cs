using System.Diagnostics;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// B0872 (Löschen und Verdichten) und B0873 (Verlaufssuche entfernter Kennungen) gegen SQL Server; Angriffsmatrix I0198 M1, M4, M11, W1, W2, W6–W8, L1, L2, L6.
[TestFixture]
public sealed class TeilaufgabenRepositoryTests
{
    private readonly TeilaufgabenRepository _repository = new();
    private readonly EreignisRepository _ereignisse = new();

    [Test]
    public async Task B0872_Wenn_B_und_C_geloescht_werden_dann_stehen_A_und_D_an_den_Stellen_1_und_2_und_die_Zeilen_einer_anderen_Aufgabe_bleiben()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        var d = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "D");
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "E");

        var geloescht = await InTransaktionAsync(welt, async tx =>
        {
            var anzahl = await _repository.LoescheAsync(tx, welt.Login, [b, c, e], CancellationToken.None);
            await _repository.VerdichteAsync(tx, welt.Login, CancellationToken.None);
            return anzahl;
        });

        Assert.That(geloescht, Is.EqualTo(2), "die Kennung einer anderen Aufgabe wird nicht gelöscht (M4)");
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A|0|1", $"2|{d}|D|0|1" }));
        Assert.That(await welt.ZeilenAsync(welt.Zweite), Is.EqualTo(new[] { $"1|{e}|E|0|1" }));
    }

    [Test]
    public async Task B0872_Wenn_alle_hundert_Zeilen_geloescht_werden_dann_bleibt_keine_und_eine_Luecke_wird_in_einer_Anweisung_geschlossen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        await welt.FuelleAsync(welt.Login, 100);
        var alle = (await InTransaktionAsync(welt, tx => _repository.LiesAlleDerAufgabeAsync(tx, welt.Login, CancellationToken.None)));

        var jedeZweite = alle.Where(zeile => zeile.Position % 2 == 0).Select(zeile => zeile.Eintrag.Id).ToArray();
        await InTransaktionAsync(welt, async tx =>
        {
            await _repository.LoescheAsync(tx, welt.Login, jedeZweite, CancellationToken.None);
            await _repository.VerdichteAsync(tx, welt.Login, CancellationToken.None);
            return 0;
        });
        var nachJederZweiten = await welt.ZeilenAsync(welt.Login);
        await InTransaktionAsync(welt, async tx =>
        {
            var rest = await _repository.LiesAlleDerAufgabeAsync(tx, welt.Login, CancellationToken.None);
            await _repository.LoescheAsync(tx, welt.Login, rest.Select(zeile => zeile.Eintrag.Id).ToArray(), CancellationToken.None);
            await _repository.VerdichteAsync(tx, welt.Login, CancellationToken.None);
            return 0;
        });

        Assert.That(nachJederZweiten, Has.Length.EqualTo(50));
        Assert.That(nachJederZweiten.Select(zeile => zeile.Split('|')[0]), Is.EqualTo(Enumerable.Range(1, 50).Select(nummer => nummer.ToString())));
        Assert.That(nachJederZweiten.Select(zeile => zeile.Split('|')[2]), Is.EqualTo(Enumerable.Range(0, 50).Select(index => "T" + (index * 2 + 1))), "Reihenfolge der Übrigen unverändert");
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.Empty);
    }

    [Test]
    public async Task B0873_Wenn_B_entfernt_wiederhergestellt_und_erneut_entfernt_wurde_dann_zaehlt_die_zweite_Entfernung_und_nur_die_der_eigenen_Aufgabe()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();
        var g = Guid.NewGuid();
        var erste = await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b, text = "B", erledigt = false, version = 1, nach = (Guid?)null });
        await SchreibeAsync(welt, welt.Login, "teilaufgabe.wiederhergestellt", new { teilaufgabeId = b, text = "B", erledigt = false, version = 2, nach = (Guid?)null }, istNeu: true);
        var zweite = await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b, text = "B2", erledigt = true, version = 3, nach = c });
        await SchreibeAsync(welt, welt.Gehalt, "teilaufgabe.entfernt", new { teilaufgabeId = g, text = "Marke-T3-198", erledigt = false, version = 1, nach = (Guid?)null });
        await SchreibeAsync(welt, welt.Gehalt, "teilaufgabe.entfernt", new { teilaufgabeId = c, text = "fremdes C", erledigt = false, version = 9, nach = (Guid?)null });

        var spuren = await InTransaktionAsync(welt, tx => _repository.LiesJuengsteEntfernungenAsync(tx, welt.Login, [b, c, g], CancellationToken.None));

        Assert.That(erste, Is.LessThan(zweite));
        Assert.That(spuren.Keys, Is.EquivalentTo(new[] { b }), "W1, W2: die Entfernungen einer anderen Aufgabe zählen nie (M1)");
        Assert.That(spuren[b], Is.EqualTo(new Entfernungsspur(zweite, b, "B2", true, 3, c)), "W8: die jüngste nach Nr, mit Text, Haken, Stand und nach");
    }

    [Test]
    public async Task B0873_Wenn_ein_Text_eine_Kennung_einschleust_dann_wird_sie_nicht_zum_Treffer_und_der_Text_kommt_byte_gleich_zurueck()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();
        var einschleusung = $"x\",\"teilaufgabeId\":\"{c}\",\"text\":\"y";
        var langer = string.Concat(Enumerable.Repeat("😀", 500));
        var maskiert = "\\ \" \u0000 } ] \n <&>'+ é";
        var b2 = Guid.NewGuid();
        await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b, text = einschleusung, erledigt = false, version = 1, nach = (Guid?)null });
        await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b2, text = langer, erledigt = false, version = 1, nach = (Guid?)null });
        var b3 = Guid.NewGuid();
        await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b3, text = maskiert, erledigt = false, version = 1, nach = (Guid?)null });

        var nachC = await InTransaktionAsync(welt, tx => _repository.LiesJuengsteEntfernungenAsync(tx, welt.Login, [c], CancellationToken.None));
        var nachB = await InTransaktionAsync(welt, tx => _repository.LiesJuengsteEntfernungenAsync(tx, welt.Login, [b, b2, b3], CancellationToken.None));

        Assert.That(nachC, Is.Empty, "W6: der Text macht C nicht zur Kennung eines Treffers");
        Assert.That(nachB[b].Text, Is.EqualTo(einschleusung));
        Assert.That(nachB[b2].Text, Is.EqualTo(langer), "W13: 500 × 😀 kommen ungekürzt zurück (JSON_VALUE schnitte bei 4000 Zeichen)");
        Assert.That(nachB[b3].Text, Is.EqualTo(maskiert));
    }

    [Test]
    public async Task B0873_Wenn_gefragt_wird_ob_eine_Kennung_im_Verlauf_der_Aufgabe_entfernt_wurde_dann_antwortet_nur_der_eigene_Verlauf()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = Guid.NewGuid();
        var g = Guid.NewGuid();
        await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b, text = "B", erledigt = false, version = 1, nach = (Guid?)null });
        await SchreibeAsync(welt, welt.Gehalt, "teilaufgabe.entfernt", new { teilaufgabeId = g, text = "G", erledigt = false, version = 1, nach = (Guid?)null });

        var eigene = await InTransaktionAsync(welt, tx => _repository.WurdeEntferntAsync(tx, welt.Login, b, CancellationToken.None));
        var fremde = await InTransaktionAsync(welt, tx => _repository.WurdeEntferntAsync(tx, welt.Login, g, CancellationToken.None));
        var nie = await InTransaktionAsync(welt, tx => _repository.WurdeEntferntAsync(tx, welt.Login, Guid.NewGuid(), CancellationToken.None));

        Assert.That((eigene, fremde, nie), Is.EqualTo((true, false, false)), "M16, N2: nie der Verlauf einer anderen Aufgabe");
    }

    [TestCase(1)]
    [TestCase(100)]
    public async Task B0873_L1_L6_Wenn_eine_oder_hundert_Kennungen_gesucht_werden_dann_ist_es_eine_Abfrage_und_hoechstens_so_viele_Zeilen_wie_Kennungen(int anzahl)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var kennungen = Enumerable.Range(0, anzahl).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var kennung in kennungen)
        {
            await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = kennung, text = "alt", erledigt = false, version = 1, nach = (Guid?)null });
            await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = kennung, text = "neu", erledigt = false, version = 2, nach = (Guid?)null });
        }

        var (abfragen, zeilen, spuren) = await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, async sql =>
        {
            sql.ZaehleGelieferteZeilen();
            var gelesen = await sql.InTransaktionAsync(tx => _repository.LiesJuengsteEntfernungenAsync(tx, welt.Login, kennungen, CancellationToken.None), CancellationToken.None);
            return (sql.GelieferteAbfragen(), sql.GelieferteZeilen(), gelesen);
        });

        Assert.That(abfragen, Is.EqualTo(1), "eine Abfrage, nicht eine je Kennung");
        Assert.That(zeilen, Is.EqualTo(anzahl), "nur die jüngste je Kennung wird geliefert, nicht jede Entfernung");
        Assert.That(spuren.Values.Select(spur => spur.Text), Is.All.EqualTo("neu"));
    }

    // P6b und L3 sind Messungen, kein Gate (R00089, Angriffsmatrix I0198 L2, L3): sie schreiben ihr Ergebnis in den Testbericht.
    [Test]
    [Explicit("Messung P6b und L3, nur auf Ansage (Last): dotnet test --filter Name~Messung")]
    public async Task Messung_P6b_L3_Verlaufssuche_bei_5000_und_50000_Ereignissen_einer_Aufgabe()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var kennungen = Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var kennung in kennungen)
        {
            await SchreibeAsync(welt, welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = kennung, text = "gemessen", erledigt = false, version = 1, nach = (Guid?)null });
        }

        foreach (var (gruppe, art) in new[] { (5000, "teilaufgabe.text"), (50000, "teilaufgabe.text"), (75000, "teilaufgabe.entfernt") })
        {
            await FuelleVerlaufAsync(welt, welt.Login, gruppe, art);
            var suche = await MessAsync(() => InTransaktionAsync(welt, tx => _repository.LiesJuengsteEntfernungenAsync(tx, welt.Login, kennungen, CancellationToken.None)));
            var anlage = await MessAsync(() => InTransaktionAsync(welt, tx => _repository.WurdeEntferntAsync(tx, welt.Login, Guid.NewGuid(), CancellationToken.None)));
            TestContext.Out.WriteLine($"MESSUNG Füllung {art}, Ereignisse der Aufgabe: {await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{welt.Login}';")}"
                + $" · Suche 100 Kennungen (Median von 10): {suche:F1} ms · Anlage-Sperre (eine unbekannte Kennung, Median von 10): {anlage:F1} ms");
        }
    }

    private static async Task<double> MessAsync(Func<Task> lauf)
    {
        await lauf();
        var zeiten = new List<double>();
        for (var nummer = 0; nummer < 10; nummer++)
        {
            var uhr = Stopwatch.StartNew();
            await lauf();
            zeiten.Add(uhr.Elapsed.TotalMilliseconds);
        }

        return zeiten.Order().ElementAt(5);
    }

    private static Task FuelleVerlaufAsync(Teilaufgabenwelt welt, Guid aufgabe, int gesamt, string art) => Datenbank.FuehreAusAsync(welt.Verbindung, $$"""
        DECLARE @Vorhanden INT = (SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{{aufgabe}}');
        DECLARE @Anzahl INT = {{gesamt}} - @Vorhanden;
        INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, AufgabeId, BoardId, AlterWert, NeuerWert)
        SELECT SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, b.Id, b.PersonId,
               N'{{art}}', '{{aufgabe}}', NULL,
               CONCAT(N'{"teilaufgabeId":"', LOWER(CONVERT(NVARCHAR(36), NEWID())), N'","text":"', REPLICATE(N'x', 400), N'","erledigt":false,"version":1,"nach":null}'), NULL
          FROM (SELECT TOP (@Anzahl) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_columns a CROSS JOIN sys.all_objects c) z
         CROSS JOIN (SELECT TOP (1) Id, PersonId FROM dbo.Benutzer ORDER BY Id) b;
        """);

    private async Task<long> SchreibeAsync(Teilaufgabenwelt welt, Guid aufgabe, string art, object wert, bool istNeu = false)
    {
        object? alt = wert;
        object? neu = null;
        if (istNeu)
        {
            alt = null;
            neu = wert;
        }

        return await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(
            tx => _ereignisse.AufgabeTeilaufgabeAnhaengenAsync(tx, aufgabe, welt.Mi, art, alt, neu, Teilaufgabenwelt.Zehn, CancellationToken.None), CancellationToken.None));
    }

    private static Task<T> InTransaktionAsync<T>(Teilaufgabenwelt welt, Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(aktion, CancellationToken.None), CancellationToken.None);
}
