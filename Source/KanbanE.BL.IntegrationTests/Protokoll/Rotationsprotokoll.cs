using System.Text.Json;
using KanbanE.BL.Konfiguration;
using KanbanE.BL.Protokoll;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Protokoll;

internal sealed class Rotationsprotokoll : IDisposable
{
    private readonly DirectoryInfo _ordner = Directory.CreateTempSubdirectory("kanbanE-Rotation-");

    private Protokolleinstellungen Einstellungen => new(_ordner.FullName, Protokollstufe.Information);

    internal string[] LegeDateienAn(params string[] namen)
    {
        foreach (var name in namen)
        {
            File.WriteAllText(Pfad(name), "vorhanden");
        }

        return namen;
    }

    internal void BelegeDateiVor(string datei, long laengeInByte)
    {
        using var strom = File.Create(Pfad(datei));
        strom.SetLength(laengeInByte);
    }

    internal void SchreibeEineZeile()
    {
        using var logger = OeffneLogger();
        SchreibeZeile(logger, 1);
    }

    internal Logger OeffneLogger() => Protokollaufbau.Baue(Einstellungen);

    internal void Schreibe(int[] eintraege)
    {
        const long dateigrenzeInByte = 2_000;
        using var logger = OeffneLoggerMitDateigrenze(dateigrenzeInByte);
        foreach (var eintrag in eintraege)
        {
            SchreibeZeile(logger, eintrag);
        }
    }

    internal Logger OeffneLoggerMitDateigrenze(long dateigrenzeInByte) => Protokollaufbau.Baue(Einstellungen, dateigrenzeInByte);

    internal string[] Dateinamen() => _ordner.GetFiles().Select(datei => datei.Name).ToArray();

    internal long Dateilaenge(string datei) => new FileInfo(Pfad(datei)).Length;

    internal int LiesEintrag(string datei, long startpositionInByte = 0)
    {
        using var strom = File.OpenRead(Pfad(datei));
        strom.Position = startpositionInByte;
        using var leser = new StreamReader(strom);
        return LiesNummer(leser.ReadToEnd());
    }

    internal IEnumerable<int> LiesEintraege(string datei) => File.ReadLines(Pfad(datei)).Select(LiesNummer);

    public void Dispose() => _ordner.Delete(recursive: true);

    private string Pfad(string datei) => Path.Combine(_ordner.FullName, datei);

    private static void SchreibeZeile(Logger logger, int eintrag)
    {
        logger.Information("rotation.probe fortlaufender Protokolleintrag mit Nummer {Nummer}", eintrag);
    }

    private static int LiesNummer(string zeile)
    {
        using var json = JsonDocument.Parse(zeile);
        return json.RootElement.GetProperty("nummer").GetInt32();
    }
}
