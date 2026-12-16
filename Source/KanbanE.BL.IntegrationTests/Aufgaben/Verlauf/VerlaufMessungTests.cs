using System.Diagnostics;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Verlauf;

// B1804 (I0113): Messung, kein Assert auf Zeit oder Lesezugriffe im Gate — die Werte stehen in der Ausgabe und im Bericht des entwicklers; die Klasse läuft mit (sonst fehlt ihr Ergebnis im Abgleich der Testauswahl). 10 000 Ereignisse einer Aufgabe über beide Tabellen; erste Seite und tiefe Seite
// (Zeit, Nummer) mit limit 50. Über 50 ms oder 5 000 logischen Lesezugriffen je Seite wäre ein Index per Migration nötig.
[TestFixture]
[Category("Messung")]
public sealed class VerlaufMessungTests
{
    [Test]
    public async Task B1804_Messung_der_ersten_und_einer_tiefen_Seite_bei_10000_Ereignissen()
    {
        await using var w = await Verlaufswelt.AnlegenAsync();
        var aufgabe = await w.LegeAnAsync(w.Welt.E, "Messung");
        var mi = w.Welt.Ad;
        await Datenbank.FuehreAusAsync(w.Verbindung, $"""
            INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, AufgabeId, BoardId, AlterWert, NeuerWert)
                 SELECT TOP (5000) DATEADD(SECOND, ROW_NUMBER() OVER (ORDER BY (SELECT 1)), CAST('2026-11-29T00:00:00' AS DATETIME2(7))), SYSDATETIMEOFFSET(), 0, {mi.Id}, {mi.EigenePersonId}, N'aufgabe.titel', '{aufgabe}', NULL, N'a', N'b'
                   FROM sys.all_objects a CROSS JOIN sys.all_objects b;
            INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
                 SELECT TOP (5000) DATEADD(SECOND, ROW_NUMBER() OVER (ORDER BY (SELECT 1)), CAST('2026-11-29T00:00:00' AS DATETIME2(7))), SYSDATETIMEOFFSET(), 0, {mi.Id}, {mi.EigenePersonId}, '{aufgabe}', {w.Welt.E.Id},
                        {w.Spalte(w.Welt.E, "In Arbeit")}, {w.Spalte(w.Welt.E, "Erledigt")}
                   FROM sys.all_objects a CROSS JOIN sys.all_objects b;
            """);

        await w.LiesAsync(mi, aufgabe, 50);
        var uhr = Stopwatch.StartNew();
        var erste = await w.LiesGezaehltAsync(mi, aufgabe, 50);
        var ersteMs = uhr.Elapsed.TotalMilliseconds;
        var tief = erste.Lesung.Weiter!;
        for (var i = 0; i < 150; i++)
        {
            tief = (await w.LiesAsync(mi, aufgabe, 50, tief)).Weiter!;
        }

        uhr.Restart();
        var tiefeSeite = await w.LiesGezaehltAsync(mi, aufgabe, 50, tief);
        var tiefMs = uhr.Elapsed.TotalMilliseconds;
        TestContext.Out.WriteLine($"MESSUNG B1804: erste Seite {ersteMs:F1} ms, tiefe Seite (Nr {tiefeSeite.Lesung.Zeilen[0].Nr}) {tiefMs:F1} ms, Anzahl {erste.Lesung.Anzahl}");
        TestContext.Out.WriteLine("MESSUNG B1804: " + await w.LiesLogischeLesezugriffeAsync());
    }
}
