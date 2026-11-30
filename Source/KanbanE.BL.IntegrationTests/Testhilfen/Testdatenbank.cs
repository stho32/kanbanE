using System.Data;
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
        await Datenbankaufraeumer.VorDerErstenDatenbankAsync();
        var laufkennung = lauf.ToString("N")[..8];
        var name = $"{Praefix}{laufkennung}_{Guid.NewGuid():N}";
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"CREATE DATABASE [{name}] COLLATE Latin1_General_100_CI_AS_SC_UTF8";
        await befehl.ExecuteNonQueryAsync();
        return new Testdatenbank(name);
    }

    public async Task LoeschenAsync(Func<Task>? beobachteVorDemLoeschen = null)
    {
        LeereVerbindungspool();
        if (beobachteVorDemLoeschen is not null)
        {
            await beobachteVorDemLoeschen();
        }

        await LoeschenOhnePoolLeerenAsync();
    }

    private void LeereVerbindungspool()
    {
        using var poolverbindung = new SqlConnection(Verbindungszeichenfolge);
        SqlConnection.ClearPool(poolverbindung);
    }

    internal async Task LoeschenOhnePoolLeerenAsync()
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        var sqlBezeichner = "[" + Name.Replace("]", "]]", StringComparison.Ordinal) + "]";
        befehl.CommandText = $"""
            BEGIN TRY
                IF DB_ID(@name) IS NOT NULL
                BEGIN
                    ALTER DATABASE {sqlBezeichner} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE {sqlBezeichner};
                END;
            END TRY
            BEGIN CATCH
                IF DB_ID(@name) IS NOT NULL
                    THROW;
            END CATCH;
            """;
        befehl.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = Name;
        await befehl.ExecuteNonQueryAsync();
    }

    internal static Task LoeschenAsync(string name)
    {
        var istTestdatenbank = name.StartsWith(Praefix, StringComparison.Ordinal);
        if (!istTestdatenbank)
        {
            throw new ArgumentException("Nur Testdatenbanken dürfen gelöscht werden.", nameof(name));
        }

        return new Testdatenbank(name).LoeschenAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await LoeschenAsync();
    }
}
