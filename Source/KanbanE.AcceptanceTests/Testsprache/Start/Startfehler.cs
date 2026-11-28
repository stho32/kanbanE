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

    public static async Task<Startverweigerung> WennKanbanEStartet(string datenbank, int? port, string adresse = "127.0.0.1", string? logStufe = null)
    {
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank, adresse, port, logStufe: logStufe);
        return await Startverweigerung.StarteAsync(konfiguration);
    }

    public static async Task<Startverweigerung> WennDerLogOrdnerUnterEinerDateiLiegtAsync(string datenbank, int port)
    {
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank, "127.0.0.1", port, logOrdner: "datei.txt/log");
        await File.WriteAllTextAsync(Path.Combine(konfiguration.Ordner, "datei.txt"), "kein Ordner");
        return await Startverweigerung.StarteAsync(konfiguration);
    }

    public static async Task<Startverweigerung> WennDieTagesdateiBlockiertIstAsync(string datenbank, int port, Tagesdatei art)
    {
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank, "127.0.0.1", port);
        Directory.CreateDirectory(konfiguration.Logordner);
        art.Lege(konfiguration.Tagesdatei);
        try
        {
            return await Startverweigerung.StarteAsync(konfiguration);
        }
        finally
        {
            art.Gib(konfiguration.Tagesdatei);
        }
    }

    public static async Task DannStartetKanbanEOhneFehler(string datenbank, int port)
    {
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank, "127.0.0.1", port);
        await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
        var auskunft = await instanz.RufeInstanzAsync();
        Assert.That(auskunft.Adresse, Is.EqualTo($"https://127.0.0.1:{port}"));
        Assert.That((await instanz.WarteAufStartzeileAsync()).Ereignis, Is.EqualTo("start.bereit"));
    }
}

internal abstract record Tagesdatei
{
    public static readonly Tagesdatei Verzeichnis = new VerzeichnisAlsZiel();
    public static readonly Tagesdatei Schreibgeschuetzt = new SchreibgeschuetzteDatei();

    public abstract void Lege(string pfad);

    public virtual void Gib(string pfad)
    {
    }

    private sealed record VerzeichnisAlsZiel : Tagesdatei
    {
        public override void Lege(string pfad) => Directory.CreateDirectory(pfad);
    }

    private sealed record SchreibgeschuetzteDatei : Tagesdatei
    {
        public override void Lege(string pfad)
        {
            File.WriteAllText(pfad, "{\"ereignis\":\"vorher\"}\n");
            File.SetUnixFileMode(pfad, UnixFileMode.UserRead);
            var darfTrotzdemSchreiben = TryWrite(pfad);
            Assume.That(darfTrotzdemSchreiben, Is.False, "Dieser Benutzer darf in eine schreibgeschützte Datei schreiben (root).");
        }

        public override void Gib(string pfad) => File.SetUnixFileMode(pfad, UnixFileMode.UserRead | UnixFileMode.UserWrite);

        private static bool TryWrite(string pfad)
        {
            try
            {
                using var datei = new FileStream(pfad, FileMode.Append, FileAccess.Write);
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
