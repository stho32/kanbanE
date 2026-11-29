using System.Data;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Legt Karten mit frei gewählter Position an; der Schreibweg der Anwendung vergibt nur „oben“. Jede Karte bekommt eine Aufgabe
// ohne Nummer mit dem Titel „Aufgabe <erste 8 Zeichen der Kennung>“, angelegt vom Anleger des Boards.
internal static class Platzanlage
{
    private const string LiesBoard = """
        SELECT Id, AngelegtVonBenutzerId
          FROM dbo.Board
         WHERE Slug = @Slug;
        """;

    public static async Task PlatziereAsync(string verbindungszeichenfolge, string slug, string spalte, IReadOnlyList<(Guid Aufgabe, long Position)> plaetze)
    {
        var spalteId = await Datenbankleser.SpalteAsync(verbindungszeichenfolge, slug, spalte);
        var (boardId, anleger) = await BoardAsync(verbindungszeichenfolge, slug);
        using var aufgaben = BaueAufgaben(plaetze, anleger);
        using var platztabelle = BauePlaetze(plaetze, boardId, spalteId);
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        using (var kopie = new SqlBulkCopy(verbindung) { DestinationTableName = "dbo.Aufgabe" })
        {
            foreach (DataColumn spaltenname in aufgaben.Columns)
            {
                kopie.ColumnMappings.Add(spaltenname.ColumnName, spaltenname.ColumnName);
            }

            await kopie.WriteToServerAsync(aufgaben);
        }

        using var platzkopie = new SqlBulkCopy(verbindung) { DestinationTableName = "dbo.Platz" };
        await platzkopie.WriteToServerAsync(platztabelle);
    }

    private static DataTable BaueAufgaben(IReadOnlyList<(Guid Aufgabe, long Position)> plaetze, int anleger)
    {
        var tabelle = new DataTable();
        tabelle.Columns.Add("Id", typeof(Guid));
        tabelle.Columns.Add("Titel", typeof(string));
        tabelle.Columns.Add("AngelegtAm", typeof(DateTimeOffset));
        tabelle.Columns.Add("AngelegtVonBenutzerId", typeof(int));
        tabelle.Columns.Add("GeaendertAm", typeof(DateTimeOffset));
        tabelle.Columns.Add("GeaendertVonBenutzerId", typeof(int));
        var jetzt = DateTimeOffset.UtcNow;
        foreach (var (aufgabe, _) in plaetze)
        {
            tabelle.Rows.Add(aufgabe, "Aufgabe " + aufgabe.ToString()[..8], jetzt, anleger, jetzt, anleger);
        }

        return tabelle;
    }

    private static DataTable BauePlaetze(IReadOnlyList<(Guid Aufgabe, long Position)> plaetze, int boardId, int spalteId)
    {
        var tabelle = new DataTable();
        tabelle.Columns.Add("BoardId", typeof(int));
        tabelle.Columns.Add("SpalteId", typeof(int));
        tabelle.Columns.Add("Position", typeof(long));
        tabelle.Columns.Add("AufgabeId", typeof(Guid));
        foreach (var (aufgabe, position) in plaetze)
        {
            tabelle.Rows.Add(boardId, spalteId, position, aufgabe);
        }

        return tabelle;
    }

    private static async Task<(int BoardId, int Anleger)> BoardAsync(string verbindungszeichenfolge, string slug)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LiesBoard;
        befehl.Parameters.AddWithValue("@Slug", slug);
        await using var leser = await befehl.ExecuteReaderAsync();
        var gefunden = await leser.ReadAsync();
        if (!gefunden)
        {
            throw new InvalidOperationException($"Board {slug} fehlt.");
        }

        return (leser.GetInt32(0), leser.GetInt32(1));
    }
}
