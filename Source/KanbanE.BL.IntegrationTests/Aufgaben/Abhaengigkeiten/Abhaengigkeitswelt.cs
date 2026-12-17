using System.Data;
using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Boards;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Tests.Aufgaben.Abhaengigkeiten;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Abhaengigkeiten;

// Testwelt der Abhängigkeiten (Angriffsmatrix I0109, Testwelt): „Entwicklung“ und „Personal“ aus der Lesewelt; Aufgaben stellt die Testumgebung in beliebiger Zahl her (ohne Nummer), Kanten
// ebenso. Der Stapel läuft in einer eigenen Transaktion; ein Fremdhalter hält die Wächterzeile von außen.
internal sealed class Abhaengigkeitswelt : IAsyncDisposable
{
    private Abhaengigkeitswelt(Aufgabenlesewelt lese)
    {
        Lese = lese;
    }

    private int _vergebenePositionen;

    public Aufgabenlesewelt Lese { get; }

    public string Verbindung => Lese.Welt.Verbindung;

    public static async Task<Abhaengigkeitswelt> AnlegenAsync() => new(await Aufgabenlesewelt.AnlegenAsync());

    // Aufgaben mit einem Platz auf dem Board (Standard „Entwicklung“, „Zu erledigen“); ohne Nummer. Die Positionen laufen über alle Aufrufe weiter, auch neben den Aufgaben der Welt (ab 100 000).
    public async Task<Guid[]> LegeAufgabenAnAsync(int anzahl, Board? board = null, string spalte = "Zu erledigen")
    {
        var ab = 100_000 + _vergebenePositionen;
        _vergebenePositionen += anzahl;
        return [.. await Lese.Welt.PlatziereVieleAsync(board ?? Lese.Entwicklung, spalte, anzahl, ab)];
    }

    // Kanten „a braucht b“ nach dem Graphmuster: Knoten i ist aufgaben[i].
    public async Task LegeKantenAnAsync(Graphmuster graph, IReadOnlyList<Guid> aufgaben)
    {
        using var tabelle = new DataTable();
        tabelle.Columns.Add("AufgabeId", typeof(Guid));
        tabelle.Columns.Add("VorgaengerId", typeof(Guid));
        foreach (var (aufgabe, vorgaenger) in graph.Kanten)
        {
            tabelle.Rows.Add(aufgaben[aufgabe], aufgaben[vorgaenger]);
        }

        await using var sql = new SqlConnection(Verbindung);
        await sql.OpenAsync();
        await Kopiere(sql, tabelle, "dbo.AufgabeBraucht");
    }

    private static async Task Kopiere(SqlConnection sql, DataTable tabelle, string ziel)
    {
        using var kopie = new SqlBulkCopy(sql) { DestinationTableName = ziel };
        foreach (DataColumn spalte in tabelle.Columns)
        {
            kopie.ColumnMappings.Add(spalte.ColumnName, spalte.ColumnName);
        }

        await kopie.WriteToServerAsync(tabelle);
    }

    // Der Stapel in einer eigenen Transaktion; die Rundreisen sind die des Stapels allein (nicht Beginn und Ende der Transaktion).
    public async Task<(Stapelergebnis Ergebnis, long RundreisenDesStapels)> SchreibeAsync(Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung, Guid aufgabe, Guid gegenstueck,
        AbhaengigkeitRepository? ablage = null, int hoechsteBesuchte = Abhaengigkeitsgrenzen.HoechsteBesuchte, int hoechsteEbenen = Abhaengigkeitsgrenzen.HoechsteEbenen)
    {
        var benutzt = ablage ?? new AbhaengigkeitRepository();
        return await new SqlZugriff().MitVerbindungAsync(Verbindung, async sql =>
        {
            sql.ZaehleGelieferteZeilen();
            return await sql.InTransaktionAsync(async tx =>
            {
                var vorher = sql.Serverrundreisen();
                var ergebnis = await benutzt.SchreibeAsync(tx, art, richtung, aufgabe, gegenstueck, hoechsteBesuchte, hoechsteEbenen, CancellationToken.None);
                return (ergebnis, sql.Serverrundreisen() - vorher);
            }, CancellationToken.None);
        });
    }

    // Eine Aufgabe, die die Anwendung anlegt (mit Titel und Nummer des Kreises des Boards), auf dem Board in der Spalte.
    public Task<Guid> LegeAnAsync(Board board, string titel, string spalte = "Zu erledigen") => Lese.LegeAnAsync(board, titel, spalte);

    // Kante „aufgabe braucht vorgaenger“ ohne den Stapel (die Ablage ist hier nicht das Testziel).
    public Task BrauchtAsync(Guid aufgabe, Guid vorgaenger) =>
        Datenbank.FuehreAusAsync(Verbindung, $"INSERT INTO dbo.AufgabeBraucht (AufgabeId, VorgaengerId) VALUES ('{aufgabe}', '{vorgaenger}');");

    // Kante „a verwandt b“ in der Ordnung, die SQL Server vorgibt (nicht .NET).
    public Task VerwandtAsync(Guid a, Guid b) => Datenbank.FuehreAusAsync(Verbindung, $"""
        INSERT INTO dbo.AufgabeVerwandt (NiedrigId, HochId)
             SELECT CASE WHEN CAST('{a}' AS UNIQUEIDENTIFIER) < CAST('{b}' AS UNIQUEIDENTIFIER) THEN '{a}' ELSE '{b}' END,
                    CASE WHEN CAST('{a}' AS UNIQUEIDENTIFIER) < CAST('{b}' AS UNIQUEIDENTIFIER) THEN '{b}' ELSE '{a}' END;
        """);

    // Setzt den Platz der Aufgabe auf dem Board in eine andere Spalte (ohne Folgen für die Positionen der anderen).
    public Task VerschiebeAsync(Guid aufgabe, Board board, string spalte) => Datenbank.FuehreAusAsync(Verbindung, $"""
        UPDATE dbo.Platz
           SET SpalteId = {Boardwelt.Spalte(board, spalte).Id}, Position = Position + 100000
         WHERE AufgabeId = '{aufgabe}'
           AND BoardId = {board.Id};
        """);

    public Task ArchiviereAsync(Board board) => Datenbank.FuehreAusAsync(Verbindung, $"""
        UPDATE dbo.Board
           SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {Lese.Welt.Superadmin.Id}
         WHERE Id = {board.Id};
        """);

    // Viele Kanten „aufgabe braucht vorgaenger“ auf einmal (Spannenproben der Obergrenzen).
    public Task BrauchtVieleAsync(IEnumerable<Guid> aufgaben, Guid vorgaenger) => Datenbank.FuehreAusAsync(Verbindung, $"""
        INSERT INTO dbo.AufgabeBraucht (AufgabeId, VorgaengerId)
             SELECT j.Id, '{vorgaenger}'
               FROM OPENJSON(N'{System.Text.Json.JsonSerializer.Serialize(aufgaben)}') WITH (Id UNIQUEIDENTIFIER '$') j;
        """);

    // Viele Vorgänger einer Aufgabe auf einmal.
    public Task BrauchtVonVielenAsync(Guid aufgabe, IEnumerable<Guid> vorgaenger) => Datenbank.FuehreAusAsync(Verbindung, $"""
        INSERT INTO dbo.AufgabeBraucht (AufgabeId, VorgaengerId)
             SELECT '{aufgabe}', j.Id
               FROM OPENJSON(N'{System.Text.Json.JsonSerializer.Serialize(vorgaenger)}') WITH (Id UNIQUEIDENTIFIER '$') j;
        """);

    // Viele verwandte Aufgaben auf einmal, geordnet von SQL.
    public Task VerwandtMitVielenAsync(Guid aufgabe, IEnumerable<Guid> andere) => Datenbank.FuehreAusAsync(Verbindung, $"""
        INSERT INTO dbo.AufgabeVerwandt (NiedrigId, HochId)
             SELECT CASE WHEN '{aufgabe}' < j.Id THEN '{aufgabe}' ELSE j.Id END, CASE WHEN '{aufgabe}' < j.Id THEN j.Id ELSE '{aufgabe}' END
               FROM OPENJSON(N'{System.Text.Json.JsonSerializer.Serialize(andere)}') WITH (Id UNIQUEIDENTIFIER '$') j;
        """);

    public Task<IReadOnlyList<Guid>> LoeseAlleAsync(Guid aufgabe) =>
        new SqlZugriff().MitVerbindungAsync(Verbindung, sql => sql.InTransaktionAsync(tx => new AbhaengigkeitRepository().LoeseAlleAsync(tx, aufgabe, CancellationToken.None), CancellationToken.None));

    public Task<int> ZaehleBrauchtAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBraucht;");

    public Task<int> ZaehleVerwandtAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeVerwandt;");

    // Der Volldurchlauf: kein Kreis im Graphen von dbo.AufgabeBraucht (Tiefensuche über alle Kanten).
    public async Task<bool> GraphIstKreisfreiAsync()
    {
        var kanten = new Dictionary<Guid, List<Guid>>();
        await using var sql = new SqlConnection(Verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = "SELECT AufgabeId, VorgaengerId FROM dbo.AufgabeBraucht;";
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            var aufgabe = leser.GetGuid(0);
            if (!kanten.TryGetValue(aufgabe, out var liste))
            {
                liste = [];
                kanten[aufgabe] = liste;
            }

            liste.Add(leser.GetGuid(1));
        }

        var zustand = new Dictionary<Guid, int>();
        foreach (var start in kanten.Keys)
        {
            if (!ArbeiteAb(start, kanten, zustand))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ArbeiteAb(Guid start, Dictionary<Guid, List<Guid>> kanten, Dictionary<Guid, int> zustand)
    {
        var stapel = new Stack<(Guid Knoten, int Index)>();
        stapel.Push((start, 0));
        while (stapel.Count > 0)
        {
            var (knoten, index) = stapel.Pop();
            if (index == 0)
            {
                if (zustand.GetValueOrDefault(knoten) == 2)
                {
                    continue;
                }

                zustand[knoten] = 1;
            }

            var nachbarn = kanten.GetValueOrDefault(knoten) ?? [];
            if (index < nachbarn.Count)
            {
                stapel.Push((knoten, index + 1));
                var nachbar = nachbarn[index];
                var stand = zustand.GetValueOrDefault(nachbar);
                if (stand == 1)
                {
                    return false;
                }

                if (stand == 0)
                {
                    stapel.Push((nachbar, 0));
                }
            }
            else
            {
                zustand[knoten] = 2;
            }
        }

        return true;
    }

    // Sitzungen dieser Datenbank, die gerade auf eine Sperre warten (sys.dm_exec_requests, wait_type LCK_…).
    public Task<int> SperrWartendeAsync() =>
        Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE database_id = DB_ID() AND wait_type LIKE 'LCK%';");

    public async Task WarteBisWartendeAsync(int anzahl, TimeSpan frist)
    {
        var ende = DateTime.UtcNow + frist;
        while (await SperrWartendeAsync() < anzahl)
        {
            Assert.That(DateTime.UtcNow, Is.LessThan(ende), $"es warten nicht {anzahl} Sitzungen auf die Sperre");
            await Task.Delay(20);
        }
    }

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}

// Hält die Wächterzeile von außen (eine eigene Verbindung und Transaktion) und schreibt auf Wunsch eine Kante, bevor es freigibt: der deterministische Ersatz für „ein Haken zwischen Prüfung und
// Einfügen“ — im Stapel gibt es keine solche Lücke (ADR-0120 N2, Festlegung B).
internal sealed class Fremdhalter : IAsyncDisposable
{
    private readonly SqlConnection _verbindung;
    private readonly SqlTransaction _transaktion;

    private Fremdhalter(SqlConnection verbindung, SqlTransaction transaktion)
    {
        _verbindung = verbindung;
        _transaktion = transaktion;
    }

    public static async Task<Fremdhalter> HaeltAsync(string verbindung)
    {
        var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        var transaktion = sql.BeginTransaction();
        var halter = new Fremdhalter(sql, transaktion);
        await halter.FuehreAusAsync("SELECT Id FROM dbo.AbhaengigkeitSperre WITH (UPDLOCK, HOLDLOCK) WHERE Id = 1;");
        return halter;
    }

    public async Task FuehreAusAsync(string sql)
    {
        await using var befehl = _verbindung.CreateCommand();
        befehl.Transaction = _transaktion;
        befehl.CommandText = sql;
        await befehl.ExecuteNonQueryAsync();
    }

    public Task SchreibeBrauchtAsync(Guid aufgabe, Guid vorgaenger) =>
        FuehreAusAsync($"INSERT INTO dbo.AufgabeBraucht (AufgabeId, VorgaengerId) VALUES ('{aufgabe}', '{vorgaenger}');");

    public async Task GibFreiAsync()
    {
        await _transaktion.CommitAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _transaktion.DisposeAsync();
        await _verbindung.DisposeAsync();
    }
}
