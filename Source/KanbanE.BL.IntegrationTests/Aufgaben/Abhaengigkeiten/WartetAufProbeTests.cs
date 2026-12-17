using System.Data;
using System.Xml.Linq;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Abhaengigkeiten;

// B1783 (R00166 K10, ADR-0120 Entscheidung 5 Variante B, Angriffsmatrix I0109 Z75): die Probe vor dem Kriterium. Eine Kartenseite mit 51 Karten zu je 20 Vorgängern (Vorgänger auf 1 bis 3
// Boards), die Erledigt-Spalte des Boards erst mit 1 000, dann mit 10 000 Karten: „wartet auf“ der Seite ist eine Anweisung und liest aus jeder Tabelle gleich viele Zeilen (Zähler aus
// STATISTICS XML — ActualRowsRead je Seek/Scan — und STATISTICS IO, keine Wanduhr). Die Probe bleibt als Test: ein Fragment, das mit der Spaltengröße wächst, wird hier rot.
[TestFixture]
public sealed class WartetAufProbeTests
{
    private const int Karten = 51;
    private const int VorgaengerJeKarte = 20;
    private const int Drittel = Karten * VorgaengerJeKarte / 3;

    [Test]
    public async Task Die_Abfrage_wartet_auf_liest_bei_1000_und_bei_10000_Karten_der_Erledigt_Spalte_gleich_viele_Zeilen()
    {
        var (klein, aufbau) = await MessErledigtspalteAsync(1000);
        var (gross, _) = await MessErledigtspalteAsync(10000);

        Bericht("1 000 Karten in der Erledigt-Spalte", klein, aufbau);
        Bericht("10 000 Karten in der Erledigt-Spalte", gross, aufbau);
        Assert.That(klein.Zeilen, Is.EqualTo(aufbau.ErwarteteWartende), "Positivkontrolle: die Abfrage rechnet — 340 + 340 + 85 offene Vorgänger, die 255 ganz erledigten fehlen");
        Assert.That(gross.Zeilen, Is.EqualTo(aufbau.ErwarteteWartende));
        Assert.That(klein.GeleseneZeilenJeTabelle.Keys, Does.Contain("Platz"), "Positivkontrolle: der Plan nennt die Plätze der Vorgänger");
        Assert.That(gross.GeleseneZeilenJeTabelle, Is.EqualTo(klein.GeleseneZeilenJeTabelle), "gelesene Zeilen je Tabelle bei 1 000 und bei 10 000 Karten");
        Assert.That(klein.Anweisungen, Is.EqualTo(1));
        Assert.That(klein.GeleseneZeilenJeTabelle["AufgabeBraucht"], Is.EqualTo(aufbau.Kanten), "jede Kante der Seite einmal");
        Assert.That(klein.GeleseneZeilenJeTabelle["Aufgabe"], Is.LessThanOrEqualTo(3L * aufbau.Kanten), "ein Schlüsselzugriff je Kante für Vorgänger, Sichtbarkeit und Nummer — nie ein Durchlauf der Aufgabentabelle");
        Assert.That(klein.GeleseneZeilenJeTabelle["Platz"], Is.LessThanOrEqualTo(3L * aufbau.PlaetzeDerVorgaenger),
            "höchstens drei Lesungen (Platz vorhanden? offen? sichtbar?) der Plätze eines Vorgängers — keine Zeile der Erledigt-Spalte außer diesen");
    }

    private static async Task<(Messung, Aufbau)> MessErledigtspalteAsync(int karteninderspalte)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Archiv");
        var aufbau = await BauDieWeltAsync(welt, archiv, karteninderspalte);
        return (await MessAsync(welt.Welt.Verbindung, welt.Welt.Mi, aufbau.Karten), aufbau);
    }

    private static void Bericht(string titel, Messung messung, Aufbau aufbau)
    {
        TestContext.Out.WriteLine($"PROBE {titel}: Zeilen={messung.Zeilen} Anweisungen={messung.Anweisungen} Kanten={aufbau.Kanten} Plätze der Vorgänger={aufbau.PlaetzeDerVorgaenger}");
        foreach (var (tabelle, zeilen) in messung.GeleseneZeilenJeTabelle.OrderBy(eintrag => eintrag.Key, StringComparer.Ordinal))
        {
            TestContext.Out.WriteLine($"PROBE   gelesene Zeilen {tabelle}: {zeilen}");
        }

        TestContext.Out.WriteLine($"PROBE   STATISTICS IO: {messung.Io}");
    }

    private static async Task<Aufbau> BauDieWeltAsync(Aufgabenlesewelt welt, Board archiv, int karteninderspalte)
    {
        var verbindung = welt.Welt.Verbindung;
        var karten = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "Zu erledigen", Karten);
        var offenA = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "In Arbeit", Drittel);
        var erledigtSpalte = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "Erledigt", karteninderspalte);
        var erledigt = erledigtSpalte.Take(Drittel).ToArray();
        var offenB = await WeitereKartenAsync(welt, Drittel);
        await PlatziereAuchAsync(verbindung, welt.Personal, "In Arbeit", offenA.Take(Drittel / 2));
        await PlatziereAuchAsync(verbindung, welt.Personal, "Erledigt", erledigt.Take(Drittel / 2));
        await PlatziereAuchAsync(verbindung, archiv, "In Arbeit", erledigt.Take(Drittel / 4));
        var vorgaenger = offenA.Concat(erledigt).Concat(offenB).ToArray();
        await LegeKantenAnAsync(verbindung, karten, vorgaenger);
        var plaetze = await Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE AufgabeId IN (SELECT VorgaengerId FROM dbo.AufgabeBraucht);");
        return new Aufbau(karten.ToArray(), Karten * VorgaengerJeKarte, plaetze, ErwarteteWartende: 2 * Drittel + Drittel / 4);
    }

    // Weitere Aufgaben in „Zu erledigen“ hinter den ersten (PlatziereVieleAsync beginnt je Aufruf bei Position 1024).
    private static async Task<Guid[]> WeitereKartenAsync(Aufgabenlesewelt welt, int anzahl)
    {
        var aufgaben = await welt.Welt.PlatziereVieleAsync(welt.Personal, "Zu erledigen", anzahl);
        await FuehreAusAsync(welt.Welt.Verbindung, """
            UPDATE p
               SET p.BoardId = @Entwicklung, p.SpalteId = @Spalte, p.Position = p.Position + 1000000
              FROM dbo.Platz p
              JOIN OPENJSON(@Ids) WITH (Id UNIQUEIDENTIFIER '$') j ON j.Id = p.AufgabeId;
            """, ("@Entwicklung", welt.Entwicklung.Id), ("@Spalte", Boardwelt.Spalte(welt.Entwicklung, "Zu erledigen").Id),
            ("@Ids", System.Text.Json.JsonSerializer.Serialize(aufgaben)));
        return [.. aufgaben];
    }

    private static Task PlatziereAuchAsync(string verbindung, Board board, string spalte, IEnumerable<Guid> aufgaben) =>
        FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 SELECT @BoardId, @SpalteId, ROW_NUMBER() OVER (ORDER BY (SELECT 1)) * 2048, j.Id
                   FROM OPENJSON(@Ids) WITH (Id UNIQUEIDENTIFIER '$') j;
            """, ("@BoardId", board.Id), ("@SpalteId", Boardwelt.Spalte(board, spalte).Id), ("@Ids", System.Text.Json.JsonSerializer.Serialize(aufgaben)));

    private static async Task LegeKantenAnAsync(string verbindung, IReadOnlyList<Guid> karten, IReadOnlyList<Guid> vorgaenger)
    {
        using var tabelle = new DataTable();
        tabelle.Columns.Add("AufgabeId", typeof(Guid));
        tabelle.Columns.Add("VorgaengerId", typeof(Guid));
        for (var karte = 0; karte < karten.Count; karte++)
        {
            for (var nr = 0; nr < VorgaengerJeKarte; nr++)
            {
                tabelle.Rows.Add(karten[karte], vorgaenger[karte * VorgaengerJeKarte + nr]);
            }
        }

        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        using var kopie = new SqlBulkCopy(sql) { DestinationTableName = "dbo.AufgabeBraucht" };
        kopie.ColumnMappings.Add("AufgabeId", "AufgabeId");
        kopie.ColumnMappings.Add("VorgaengerId", "VorgaengerId");
        await kopie.WriteToServerAsync(tabelle);
    }

    private static async Task FuehreAusAsync(string verbindung, string sql, params (string Name, object Wert)[] parameter)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        foreach (var (name, wert) in parameter)
        {
            befehl.Parameters.AddWithValue(name, wert);
        }

        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task<Messung> MessAsync(string verbindung, KanbanE.BL.Benutzer.AngemeldeterBenutzer leser, IReadOnlyList<Guid> karten)
    {
        await using var sql = new SqlConnection(verbindung);
        var io = new System.Text.StringBuilder();
        sql.InfoMessage += (_, e) => io.AppendLine(e.Message);
        await sql.OpenAsync();
        await using (var an = sql.CreateCommand())
        {
            an.CommandText = "SET STATISTICS IO ON; SET STATISTICS XML ON;";
            await an.ExecuteNonQueryAsync();
        }

        await using var befehl = sql.CreateCommand();
        befehl.CommandText = Kartenwartet.LiesWartende;
        befehl.Parameters.AddWithValue("@AufgabeIds", System.Text.Json.JsonSerializer.Serialize(karten));
        foreach (var parameter in Sichtbarkeitsfilter.Parameter(leser))
        {
            befehl.Parameters.AddWithValue(parameter.Name, parameter.Wert);
        }

        await using var leserDaten = await befehl.ExecuteReaderAsync();
        var zeilen = 0;
        while (await leserDaten.ReadAsync())
        {
            zeilen++;
        }

        var plaene = new List<string>();
        while (await leserDaten.NextResultAsync())
        {
            while (await leserDaten.ReadAsync())
            {
                plaene.Add(leserDaten.GetString(0));
            }
        }

        return new Messung(zeilen, plaene.Count, GeleseneZeilen(plaene), io.ToString().Replace("\n", " ").Replace("\r", ""));
    }

    private static Dictionary<string, long> GeleseneZeilen(IEnumerable<string> plaene)
    {
        XNamespace ns = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";
        var summe = new Dictionary<string, long>();
        foreach (var plan in plaene)
        {
            foreach (var operation in XDocument.Parse(plan).Descendants(ns + "RelOp"))
            {
                var art = (string?)operation.Attribute("PhysicalOp") ?? string.Empty;
                var istZugriff = art.Contains("Seek", StringComparison.Ordinal) || art.Contains("Scan", StringComparison.Ordinal);
                var tabelle = (string?)operation.Elements(ns + "IndexScan").Elements(ns + "Object").FirstOrDefault()?.Attribute("Table");
                if (!istZugriff || tabelle is null)
                {
                    continue;
                }

                var name = tabelle.Trim('[', ']');
                var gelesen = operation.Descendants(ns + "RunTimeCountersPerThread")
                    .Sum(zaehler => long.Parse((string?)zaehler.Attribute("ActualRowsRead") ?? (string?)zaehler.Attribute("ActualRows") ?? "0", System.Globalization.CultureInfo.InvariantCulture));
                summe[name] = summe.GetValueOrDefault(name) + gelesen;
            }
        }

        return summe;
    }

    private sealed record Aufbau(Guid[] Karten, int Kanten, int PlaetzeDerVorgaenger, int ErwarteteWartende);

    private sealed record Messung(int Zeilen, int Anweisungen, Dictionary<string, long> GeleseneZeilenJeTabelle, string Io);
}
