using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Start;

internal static class Startfehler
{
    public static string UnerreichbareDatenbank(Testport serverport, string passwort)
    {
        return new SqlConnectionStringBuilder
        {
            DataSource = $"127.0.0.1,{serverport.Nummer}",
            UserID = "startprobe",
            Password = passwort,
            ConnectTimeout = 2,
            ConnectRetryCount = 0
        }.ConnectionString;
    }

    public static async Task<Startverweigerung> WennKanbanEStartet(string datenbank, int? port, string adresse = "127.0.0.1")
    {
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank, adresse, port);
        return await Startverweigerung.StarteAsync(konfiguration);
    }

    public static async Task DannStartetKanbanEOhneFehler(string datenbank, int port)
    {
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank, "127.0.0.1", port);
        await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
        var auskunft = await instanz.RufeInstanzAsync();
        Assert.That(auskunft.Adresse, Is.EqualTo($"https://127.0.0.1:{port}"));
        Assert.That(await instanz.WarteAufStartzeileAsync(), Does.Contain("start.bereit"));
    }
}
