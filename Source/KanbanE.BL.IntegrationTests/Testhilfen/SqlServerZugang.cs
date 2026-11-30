using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class SqlServerZugang
{
    public static string VerbindungszeichenfolgeOhneDatenbank()
    {
        return Verbindungszeichenfolge("master");
    }

    public static string VerbindungszeichenfolgeMitDatenbank(string datenbank)
    {
        return Verbindungszeichenfolge(datenbank);
    }

    private static string Verbindungszeichenfolge(string datenbank)
    {
        var port = Hole("MSSQL_PORT");
        var passwort = Hole("MSSQL_SA_PASSWORD");
        return new SqlConnectionStringBuilder
        {
            DataSource = $"127.0.0.1,{port}",
            InitialCatalog = datenbank,
            UserID = "sa",
            Password = passwort,
            TrustServerCertificate = true
        }.ConnectionString;
    }

    private static string Hole(string schluessel)
    {
        var wert = Environment.GetEnvironmentVariable(schluessel);
        if (!string.IsNullOrWhiteSpace(wert))
        {
            return wert;
        }

        var datei = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "mssql-lokal", "sa.env");
        foreach (var zeile in File.ReadAllLines(datei))
        {
            var trenner = zeile.IndexOf('=');
            if (trenner < 0)
            {
                continue;
            }

            var name = zeile[..trenner].Trim();
            if (name == schluessel)
            {
                return zeile[(trenner + 1)..].Trim();
            }
        }

        throw new InvalidOperationException($"Der Zugang zum SQL Server fehlt: {schluessel} weder in der Umgebung noch in {datei}.");
    }
}
