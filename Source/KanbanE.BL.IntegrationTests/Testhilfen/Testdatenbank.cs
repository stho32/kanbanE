using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal sealed class Testdatenbank : IAsyncDisposable
{
    public const string Praefix = "kanbanE_Test_";
    private static readonly Guid Lauf = Guid.NewGuid();

    internal static string Laufkennung => Lauf.ToString("N")[..8];

    private Testdatenbank(string name)
    {
        Name = name;
        Verbindungszeichenfolge = SqlServerZugang.VerbindungszeichenfolgeMitDatenbank(name);
    }

    public string Name { get; }

    public string Verbindungszeichenfolge { get; }

    public static Task<Testdatenbank> AnlegenAsync() => AnlegenFuerLaufAsync(Lauf);

    internal static async Task<Testdatenbank> AnlegenFuerLaufAsync(Guid lauf)
    {
        var laufkennung = lauf.ToString("N")[..8];
        var name = $"{Praefix}{laufkennung}_{Guid.NewGuid():N}";
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"CREATE DATABASE [{name}] COLLATE Latin1_General_100_CI_AS_SC_UTF8";
        await befehl.ExecuteNonQueryAsync();
        return new Testdatenbank(name);
    }

    public async Task LoeschenAsync()
    {
        using var poolverbindung = new SqlConnection(Verbindungszeichenfolge);
        SqlConnection.ClearPool(poolverbindung);
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"""
            IF DB_ID(N'{Name}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{Name}];
            END;
            """;
        await befehl.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await LoeschenAsync();
    }
}
