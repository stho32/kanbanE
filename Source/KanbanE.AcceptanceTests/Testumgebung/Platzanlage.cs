using System.Data;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Platzanlage
{
    public static async Task PlatziereAsync(string verbindungszeichenfolge, string slug, string spalte, IReadOnlyList<(Guid Aufgabe, long Position)> plaetze)
    {
        var spalteId = await Datenbankleser.SpalteAsync(verbindungszeichenfolge, slug, spalte);
        using var tabelle = new DataTable();
        tabelle.Columns.Add("BoardId", typeof(int));
        tabelle.Columns.Add("SpalteId", typeof(int));
        tabelle.Columns.Add("Position", typeof(long));
        tabelle.Columns.Add("AufgabeId", typeof(Guid));
        var boardId = await BoardIdAsync(verbindungszeichenfolge, slug);
        foreach (var (aufgabe, position) in plaetze)
        {
            tabelle.Rows.Add(boardId, spalteId, position, aufgabe);
        }

        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        using var kopie = new SqlBulkCopy(verbindung) { DestinationTableName = "dbo.Platz" };
        await kopie.WriteToServerAsync(tabelle);
    }

    private static async Task<int> BoardIdAsync(string verbindungszeichenfolge, string slug)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id FROM dbo.Board WHERE Slug = @Slug";
        befehl.Parameters.AddWithValue("@Slug", slug);
        return (int)(await befehl.ExecuteScalarAsync() ?? throw new InvalidOperationException($"Board {slug} fehlt."));
    }
}
