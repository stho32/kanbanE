using System.Diagnostics;
using System.Text.RegularExpressions;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Uebersicht;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Uebersicht;

[TestFixture]
public sealed class BoarduebersichtAufwandTests
{
    [Test]
    public async Task F2_F3_Fuenf_grosse_Boards_ausserhalb_des_Fensters_kosten_keine_Platzlesung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(welt, 10000);
        // Der Index hat schon vor der Messung eine Wurzel, Zwischenebene und Blätter. Sonst misst man den Ebenenwechsel mit.
        await Uebersichtsbestand.KartenAsync(welt, "board-09999", 100000);
        var vorher = await LeseaufwandAsync(welt, welt.Superadmin);
        Assert.That(vorher, Is.Positive);
        for (var n = 41; n <= 45; n++)
        {
            await Uebersichtsbestand.KartenAsync(welt, $"board-{n:00000}", 10000);
        }
        Assert.That(await LeseaufwandAsync(welt, welt.Superadmin), Is.EqualTo(vorher));
        Assert.That(await LeseaufwandAsync(welt, welt.Mi, "Geheim-7Q"), Is.Zero);
        Assert.That(await LeseaufwandAsync(welt, welt.Mi, "zzzz"), Is.Zero);
        var seite = await LiesAsync(welt, welt.Superadmin, 1, 50, null);
        Assert.That(seite.Boards.Count(b => b.Karten == 10000), Is.EqualTo(5));
    }

    private static async Task<int> LeseaufwandAsync(Boardwelt welt, AngemeldeterBenutzer wer, string? q = null)
    {
        // Originalbefehl einschließlich Parameter beobachten und unverändert unter STATISTICS IO wiederholen.
        SqlCommand? kopie = null;
        using (var zaehler = new Befehlszaehler(welt.Verbindung, befehl => kopie = befehl.Clone()))
        {
            var seite = await LiesAsync(welt, wer, 1, 25, q);
            Assert.That(seite.Boards, Has.Count.EqualTo(q is null ? 25 : 0));
            Assert.That(zaehler.Stand, Is.EqualTo(1));
        }
        await using var befehl = kopie!;
        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        var werte = new List<int>();
        verbindung.InfoMessage += (_, e) =>
        {
            foreach (Match m in Regex.Matches(e.Message, @"'Platz'.*?logical reads (\d+)"))
            {
                werte.Add(int.Parse(m.Groups[1].Value));
            }
            if (e.Message.Contains("'Platz'")) TestContext.Out.WriteLine(e.Message);
        };
        befehl.Connection = verbindung;
        befehl.CommandText = "SET LANGUAGE us_english; SET STATISTICS IO ON;\n" + befehl.CommandText;
        await befehl.ExecuteNonQueryAsync();
        return werte.Sum();
    }

    [Test, Explicit("Lastbeobachtung R00122, kein Zeit-Assert")]
    public async Task Messprobe()
    {
        await using var klein = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(klein);
        await MesseAsync(klein, 1, 25);
        await using var gross = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Uebersichtsbestand.AnlegenAsync(gross, 10000);
        await MesseAsync(gross, 50, 50, "titel");
        for (var n = 41; n <= 45; n++)
        {
            await Uebersichtsbestand.KartenAsync(gross, $"board-{n:00000}", 10000);
        }
        await MesseAsync(gross, 1, 50);
    }

    private static async Task MesseAsync(Boardwelt welt, int seite, int groesse, string? sortierung = null)
    {
        var zeiten = new List<double>();
        for (var n = -10; n < 200; n++)
        {
            var start = Stopwatch.GetTimestamp();
            var gelesen = await LiesAsync(welt, welt.Superadmin, seite, groesse, null, sortierung);
            var dauer = Stopwatch.GetElapsedTime(start);
            Assert.That(gelesen.Boards, Has.Count.EqualTo(groesse));
            if (n >= 0)
            {
                zeiten.Add(dauer.TotalMilliseconds);
            }
        }
        TestContext.Out.WriteLine($"Seite {seite} zu {groesse}: p95 {zeiten.Order().ElementAt(189):F2} ms");
    }

    private static async Task<Boarduebersichtergebnis.Gefunden> LiesAsync(Boardwelt welt, AngemeldeterBenutzer wer, int seite, int groesse, string? q, string? sortierung = null)
    {
        var lesen = new BoardUebersichtLesen(welt.Verbindung);
        return (Boarduebersichtergebnis.Gefunden)await lesen.AusfuehrenAsync(wer, new(null, false), new(sortierung, false),
            new(seite.ToString(), false), new(groesse.ToString(), false), new(q, false), default);
    }
}
