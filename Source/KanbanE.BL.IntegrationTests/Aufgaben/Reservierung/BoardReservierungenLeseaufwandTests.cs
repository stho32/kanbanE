using System.Xml.Linq;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// R00165 F0151 B1766, Angriffsmatrix I0074 C1, C2, E3: die Arbeit der Liste hängt an den lebenden Reservierungen, nie an den nicht reservierten oder abgelaufenen Zeilen. Gezählt wird
// ActualRowsRead aus dem Plan (keine Wanduhr). Ein Board mit 10 000 Plätzen, 5 000 abgelaufenen Reservierungen und 1, 10, dann 30 lebenden.
[TestFixture]
public sealed class BoardReservierungenLeseaufwandTests
{
    private const int Plaetze = 10_000;
    private const int Abgelaufene = 5_000;
    private const int Limit = 50;

    [Test]
    public async Task C1_C2_Wenn_das_Board_10000_Plaetze_und_5000_abgelaufene_Reservierungen_hat_dann_liest_die_Seite_hoechstens_limit_plus_1_und_die_Anzahl_hoechstens_die_lebenden_Zeilen()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var aufgaben = await BauAsync(welt);
        var lebendBisher = 0;

        foreach (var lebend in new[] { 1, 10, 30 })
        {
            await new Reservierungsleser(welt).LegeReservierungenAnAsync(welt.Entw, "lauf-7",
                aufgaben.Skip(Abgelaufene + lebendBisher).Take(lebend - lebendBisher).Select((aufgabe, index) => (aufgabe, Reservierungswelt.Jetzt.AddMinutes(-1 - lebendBisher - index))));
            lebendBisher = lebend;

            var seite = await MessAsync(welt, BoardReservierungenRepository.ZeilenabfrageText(false), Limit + 1);
            var anzahl = await MessAsync(welt, BoardReservierungenRepository.AnzahlabfrageText, Limit + 1);

            TestContext.Out.WriteLine($"PROBE lebend={lebend}: Seite gelesen={seite}, Anzahl gelesen={anzahl}");
            Assert.That(seite, Is.GreaterThan(0), "Positivkontrolle: der Plan nennt Zugriffe auf die Reservierungen");
            Assert.That(seite, Is.LessThanOrEqualTo(Limit + 1), $"Seite bei {lebend} lebenden: höchstens limit + 1 Reservierungszeilen");
            Assert.That(anzahl, Is.LessThanOrEqualTo(lebend), $"Anzahl bei {lebend} lebenden: höchstens so viele wie lebende");
        }
    }

    [Test]
    public async Task C1_Wenn_der_Index_fehlt_dann_liest_dieselbe_Abfrage_die_abgelaufenen_Zeilen_und_die_Probe_wird_rot()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var aufgaben = await BauAsync(welt);
        await new Reservierungsleser(welt).LegeReservierungenAnAsync(welt.Entw, "lauf-7", aufgaben.Skip(Abgelaufene).Take(30).Select((aufgabe, index) => (aufgabe, Reservierungswelt.Jetzt.AddMinutes(-1 - index))));
        await Datenbank.FuehreAusAsync(welt.Verbindung, "DROP INDEX IX_AufgabeReservierung_Beginn ON dbo.AufgabeReservierung;");
        var ohneHinweis = BoardReservierungenRepository.ZeilenabfrageText(false)
            .Replace("WITH (INDEX (IX_AufgabeReservierung_Beginn), FORCESEEK)", string.Empty, StringComparison.Ordinal);

        var gelesen = await MessAsync(welt, ohneHinweis, Limit + 1);

        Assert.That(gelesen, Is.GreaterThan(Abgelaufene), "ohne Index ist es der Durchlauf (belegt: 5 030 gelesene Zeilen für 30 Treffer)");
    }

    private static async Task<IReadOnlyList<Guid>> BauAsync(Reservierungswelt welt)
    {
        var aufgaben = await welt.Lese.Welt.PlatziereVieleAsync(welt.Lese.Entwicklung, "Zu erledigen", Plaetze, ab: 1000);
        await new Reservierungsleser(welt).LegeReservierungenAnAsync(welt.Entw, "lauf-6",
            aufgaben.Take(Abgelaufene).Select((aufgabe, index) => (aufgabe, Reservierungswelt.Jetzt.AddHours(-25).AddSeconds(-index))));
        return aufgaben;
    }

    private static async Task<long> MessAsync(Reservierungswelt welt, string sql, int mitFortsetzung)
    {
        var boardId = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT Id FROM dbo.Board WHERE Slug = N'entwicklung';");
        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using (var an = verbindung.CreateCommand())
        {
            an.CommandText = "SET STATISTICS XML ON;";
            await an.ExecuteNonQueryAsync();
        }

        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        foreach (var parameter in KanbanE.BL.Boards.Rechte.Sichtbarkeitsfilter.Parameter(welt.St))
        {
            befehl.Parameters.AddWithValue(parameter.Name, parameter.Wert);
        }

        befehl.Parameters.AddWithValue("@BoardId", boardId);
        befehl.Parameters.AddWithValue("@Jetzt", Reservierungswelt.Jetzt);
        befehl.Parameters.AddWithValue("@MitFortsetzung", mitFortsetzung);
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
        }

        var plaene = new List<string>();
        while (await leser.NextResultAsync())
        {
            while (await leser.ReadAsync())
            {
                plaene.Add(leser.GetString(0));
            }
        }

        return GeleseneZeilen(plaene, "AufgabeReservierung");
    }

    private static long GeleseneZeilen(IEnumerable<string> plaene, string tabelle)
    {
        XNamespace ns = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";
        long summe = 0;
        foreach (var plan in plaene)
        {
            foreach (var operation in XDocument.Parse(plan).Descendants(ns + "RelOp"))
            {
                var art = (string?)operation.Attribute("PhysicalOp") ?? string.Empty;
                var istZugriff = art.Contains("Seek", StringComparison.Ordinal) || art.Contains("Scan", StringComparison.Ordinal);
                var objekt = (string?)operation.Elements(ns + "IndexScan").Elements(ns + "Object").FirstOrDefault()?.Attribute("Table");
                if (!istZugriff || objekt?.Trim('[', ']') != tabelle)
                {
                    continue;
                }

                summe += operation.Descendants(ns + "RunTimeCountersPerThread")
                    .Sum(zaehler => long.Parse((string?)zaehler.Attribute("ActualRowsRead") ?? (string?)zaehler.Attribute("ActualRows") ?? "0", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        return summe;
    }
}
