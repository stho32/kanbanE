using System.Data.SqlTypes;
using System.Diagnostics;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.IntegrationTests.Aufgaben.Aendern;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Sammelwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// B1470 (ADR-0098 Maß-Proben a–c; Angriffsmatrix I0036 H1–H3, H6, H7, G7): was fünf Tausend Zeilen mit dem Server machen — keine Tabellensperre, keine Deadlocks, konstante
// Zahl der Anweisungen, Wartefolge bei zwei Aufrufen. Die Messwerte stehen in der Testausgabe.
[TestFixture]
public sealed class SammelMassTests
{
    private const string AlleFelder = "\"labels\":[\"ui\",\"Team\"],\"beschreibung\":\"Text\",\"faellig\":\"2026-12-24\"";

    [Test]
    public async Task H1_Wenn_5000_Aufgaben_mit_allen_Feldern_geschrieben_werden_dann_haelt_der_Aufruf_vor_dem_Commit_keine_Tabellensperre()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(5000);
        var sperren = "";
        var haken = new Sammelhaken(null, async (block, _) =>
        {
            if (block == 4)
            {
                sperren = await WaehlendeTabellensperrenAsync(welt.Verbindung);
            }
        }, null);

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper(a.Select((kennung, stelle) => (kennung, Titel($"N{stelle}") + "," + AlleFelder)).ToArray()), haken);

        Assert.That(Geaendert(ergebnis).Zeilen, Has.Count.EqualTo(5000));
        TestContext.Out.WriteLine($"MASS H1 Objektsperren (ohne IS/IX/Sch-S) vor dem Commit: '{sperren}'");
        Assert.That(sperren, Is.Empty, "keine OBJECT-Sperre S/U/X/SIX auf Aufgabe, Label, Beschreibung, Ereignis");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeLabel;"), Is.EqualTo(10000));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBeschreibung;"), Is.EqualTo(5000));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.EqualTo(20000));
    }

    [Test]
    public async Task H3_Wenn_zwei_Aufrufe_gegenlaeufige_Listen_senden_dann_gibt_es_keinen_Deadlock_und_nie_500()
    {
        await using var welt = await AnlegenAsync();
        var gemeinsam = await welt.LegeVieleAnAsync(200);
        var dotnetOrdnung = gemeinsam.Order().ToArray();
        var serverOrdnung = gemeinsam.OrderBy(kennung => new SqlGuid(kennung)).ToArray();
        Assert.That(dotnetOrdnung, Is.Not.EqualTo(serverOrdnung), "die Ordnung des Servers weicht von der des Programms ab");
        var deadlocks = 0;
        var aufsteigend = gemeinsam.OrderBy(kennung => new SqlGuid(kennung)).ToArray();
        var absteigend = aufsteigend.Reverse().ToArray();

        for (var lauf = 0; lauf < 100; lauf++)
        {
            var a = welt.FuehreAusAsync(welt.Mi, Koerper(aufsteigend.Select(kennung => (kennung, Titel($"A{lauf}"))).ToArray()));
            var b = welt.FuehreAusAsync(welt.Mi, Koerper(absteigend.Select(kennung => (kennung, Titel($"B{lauf}"))).ToArray()));
            try
            {
                await Task.WhenAll(a, b);
            }
            catch (SqlException fehler) when (fehler.Number == 1205)
            {
                deadlocks++;
            }
        }

        TestContext.Out.WriteLine($"MASS H3 Deadlocks (1205) in 100 gegenläufigen Doppelaufrufen mit 200 gemeinsamen Ids: {deadlocks}");
        Assert.That(deadlocks, Is.Zero);
    }

    [Test]
    public async Task H6_H7_Wenn_die_Zahl_der_Eintraege_waechst_dann_bleibt_die_Zahl_der_Anweisungen_je_Scheibe_gleich_und_5000_dauern_unter_10_s()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(5000);
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var anweisungen = new Dictionary<int, long>();
        long dauerMs = 0;

        foreach (var anzahl in new[] { 1, 10, 1000, 5000 })
        {
            var vor = zaehler.Stand;
            var uhr = Stopwatch.StartNew();
            var phasen = new List<string>();
            var haken = new Sammelhaken(_ => { phasen.Add($"gesperrt {uhr.ElapsedMilliseconds}"); return Task.CompletedTask; },
                (block, _) => { phasen.Add($"block{block} {uhr.ElapsedMilliseconds}"); return Task.CompletedTask; }, null);
            Geaendert(await welt.FuehreAusAsync(welt.Mi, Koerper(a.Take(anzahl).Select((kennung, stelle) => (kennung, Titel($"M{anzahl}-{stelle}"))).ToArray()), haken));
            uhr.Stop();
            TestContext.Out.WriteLine($"MASS H7 Phasen bei {anzahl}: {string.Join("; ", phasen)}; gesamt {uhr.ElapsedMilliseconds} ms");
            anweisungen[anzahl] = zaehler.Stand - vor;
            dauerMs = uhr.ElapsedMilliseconds;
            TestContext.Out.WriteLine($"MASS H6 {anzahl} Titeländerungen: {anweisungen[anzahl]} Anweisungen, {uhr.ElapsedMilliseconds} ms");
        }

        Assert.That(anweisungen[10], Is.EqualTo(anweisungen[1]));
        Assert.That(anweisungen[1000], Is.EqualTo(anweisungen[1]));
        Assert.That(anweisungen[5000], Is.LessThanOrEqualTo(anweisungen[1] + 5 * 4), "höchstens eine Scheibe mehr je 1000 Einträge");
        Assert.That(dauerMs, Is.LessThan(10_000), "Schranke Vision 12; Ziel unter 5 s");
    }

    [Test]
    public async Task G7_Wenn_ein_zweiter_Aufruf_mit_Version_waehrend_des_ersten_beginnt_dann_wartet_er_und_endet_veraltet()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);
        var festhalten = new TaskCompletionSource();
        var gesperrt = new TaskCompletionSource();
        var haken = new Sammelhaken(async _ =>
        {
            gesperrt.SetResult();
            await festhalten.Task;
        }, null, null);

        var erster = welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel("erster")), (a[1], Titel("erster"))), haken);
        await gesperrt.Task;
        var zweiter = welt.Aendern().AusfuehrenAsync(welt.Mi, System.Text.Encoding.UTF8.GetBytes(Koerper((a[1], Titel("zweiter") + ",\"version\":1"))));
        await welt.Felder.WarteBisEinSchreiberWartetAsync();
        Assert.That(zweiter.IsCompleted, Is.False, "der zweite wartet auf die Sperre des ersten");
        festhalten.SetResult();

        Assert.That(Geaendert(await erster).Zeilen, Has.Count.EqualTo(2));
        Assert.That(await zweiter, Is.EqualTo(new Sammelaenderungsergebnis.EintragVeraltet(0)));
        Assert.That(await welt.TitelAsync(a[1]), Is.EqualTo("erster"));
    }

    [Test]
    public async Task H2_Wenn_ein_Aufruf_mit_5000_Zeilen_vor_dem_Commit_haelt_dann_schreibt_ein_anderer_Schreiber_ungehindert()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(5001);
        var festhalten = new TaskCompletionSource();
        var vorCommit = new TaskCompletionSource();
        var haken = new Sammelhaken(null, async (block, _) =>
        {
            if (block == 4)
            {
                vorCommit.SetResult();
                await festhalten.Task;
            }
        }, null);

        var gross = welt.FuehreAusAsync(welt.Mi, Koerper(a.Take(5000).Select((kennung, stelle) => (kennung, Titel($"G{stelle}"))).ToArray()), haken);
        await vorCommit.Task;
        var nachbar = welt.Felder.AendertAsync(welt.Mi, a[5000], Felderwelt.Felder(titel: "Nachbar"));
        var fertig = await Task.WhenAny(nachbar, Task.Delay(TimeSpan.FromSeconds(20)));
        var wartebild = await WartebildAsync(welt.Verbindung) + " | Sperren: " + await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CAST(CONCAT(g.request_session_id, ':', g.resource_type, ':', g.request_mode, ':', g.request_status, 'x', g.Anzahl) AS NVARCHAR(100)), ', ')
              FROM (SELECT l.request_session_id, l.resource_type, l.request_mode, l.request_status, COUNT(*) AS Anzahl
                      FROM sys.dm_tran_locks l
                     WHERE l.resource_database_id = DB_ID()
                       AND l.resource_type IN ('KEY', 'OBJECT')
                     GROUP BY l.request_session_id, l.resource_type, l.request_mode, l.request_status) g;
            """);
        var blockierter = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT TOP 1 SUBSTRING(t.text, r.statement_start_offset / 2 + 1, 400)
              FROM sys.dm_exec_requests r
             CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) t
             WHERE r.blocking_session_id <> 0 AND r.database_id = DB_ID();
            """);
        var gehalten = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CAST(CONCAT(l.request_session_id, '/', l.request_mode, '/', l.resource_description) AS NVARCHAR(100)), ', ')
              FROM sys.dm_tran_locks l
             WHERE l.resource_database_id = DB_ID() AND l.resource_type = 'KEY' AND l.request_mode = 'U' AND l.request_status = 'GRANT';
            """);
        var nachbarschloss = await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT %%lockres%% FROM dbo.Aufgabe WITH (NOLOCK) WHERE Id = '{a[5000]}';");
        wartebild += " | gehaltenU: " + gehalten + " | Nachbarschloss: " + nachbarschloss;
        festhalten.SetResult();
        await gross;
        wartebild += " | Anweisung: " + blockierter;

        Assert.That(fertig, Is.SameAs(nachbar), "ein anderer Schreiber wartet nicht auf den Aufruf mit 5000 Zeilen: " + wartebild);
    }

    private static async Task<string> WaehlendeTabellensperrenAsync(string verbindung) =>
        await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(resource_associated_entity_id), ':', request_mode), ',')
              FROM sys.dm_tran_locks
             WHERE resource_database_id = DB_ID()
               AND resource_type = 'OBJECT'
               AND request_mode NOT IN ('IS', 'IX', 'Sch-S')
               AND request_session_id <> @@SPID;
            """) is string text ? text : "";

    private static async Task<string> WartebildAsync(string verbindung) =>
        await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(r.session_id, ' wartet auf ', r.blocking_session_id, ' ', CAST(r.wait_type AS NVARCHAR(60)) COLLATE DATABASE_DEFAULT, ' ', CAST(ISNULL(r.wait_resource, '') AS NVARCHAR(200)) COLLATE DATABASE_DEFAULT, ' auf ', o.Name), '; ')
              FROM sys.dm_exec_requests r
             OUTER APPLY (SELECT TOP 1 CAST(CONCAT(OBJECT_NAME(p.object_id), '.', i.name) AS NVARCHAR(200)) COLLATE DATABASE_DEFAULT AS Name
                            FROM sys.partitions p
                            JOIN sys.indexes i ON i.object_id = p.object_id AND i.index_id = p.index_id
                           WHERE p.hobt_id = TRY_CAST(SUBSTRING(r.wait_resource, CHARINDEX(':', r.wait_resource, 6) + 1,
                                                                CHARINDEX(' ', r.wait_resource, 6) - CHARINDEX(':', r.wait_resource, 6) - 1) AS BIGINT)) o
             WHERE r.blocking_session_id <> 0
               AND r.database_id = DB_ID();
            """) is string text ? text : "niemand wartet";
}
