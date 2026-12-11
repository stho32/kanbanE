using System.Text;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Fehlerform
{
    private const int FensterBeimZuordnenDerZeilen = 5;

    public sealed record Ergebnis(Fehlerprobe Probe, Rohantwort Erste, Rohantwort Zweite);

    public async Task<IReadOnlyList<Fehlerprobe>> BildeDiePruefmengeAsync()
    {
        var beschreibung = await new BeschreibungApi(_welt.Instanz).DokumentAsync();
        var zeilen = _welt.Wege();
        var wege = Fehlerweg.Lies(zeilen, beschreibung);
        Assert.That(Fehlerweg.FehlendeWege(zeilen, wege), Is.Null, "die Prüfmenge enthält jede Zeile api.endpunkt außer dem Fangweg");
        Assert.That(wege, Has.Count.GreaterThan(80), "Positivkontrolle: die Wege wurden gelesen");
        return Fehlerproben.Bilde(wege);
    }

    public async Task<IReadOnlyList<Ergebnis>> RufeAlleProbenAsync(IReadOnlyList<Fehlerprobe> proben, string sitzung)
    {
        var ergebnisse = new List<Ergebnis>();
        foreach (var probe in proben)
        {
            var erste = await SendeAsync(_welt.Instanz, probe, sitzung);
            var zweite = await SendeAsync(_welt.Instanz, probe, sitzung);
            ergebnisse.Add(new Ergebnis(probe, erste, zweite));
        }

        return ergebnisse;
    }

    public async Task<Ergebnis> ProvoziereDenElftenStromAsync(string sitzung)
    {
        var antwort = await _welt.VersucheDenElftenStromAsync(sitzung);
        var weg = new Fehlerweg("GET", "/api/ereignisse", "auch-key", false, false, [], ["board"]);
        var probe = new Fehlerprobe(weg, "elfter Strom", "GET", "/api/ereignisse?board=entwicklung", null, null, Ausweisart.Sitzung, "MARKE-0-0-xyz");
        var roh = new Rohantwort(antwort.Status, antwort.Kopfzeilen, Encoding.UTF8.GetBytes(antwort.Inhalt));
        return new Ergebnis(probe, roh, roh);
    }

    public async Task<IReadOnlyList<string>> WerteAusAsync(IReadOnlyList<Ergebnis> ergebnisse)
    {
        await _welt.Instanz.BeendeGeordnetAsync();
        var zeilen = _welt.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").ToList();
        var befunde = new List<string>(Fehlerform.Befunde(ergebnisse, zeilen));
        befunde.AddRange(MarkenImProtokoll(ergebnisse, _welt.Instanz.Konsolenausgabe().Concat(_welt.Instanz.RoheDateizeilen()).ToList()));
        return befunde;
    }

    // Angriffsmatrix H1: was der Aufrufer in Körper, Abfrage oder Kopf einsendet, steht in keiner Zeile von Konsole und Datei. Nur der Pfad darf
    // (gekappt und mit Schlüsselmaske) in der Zeile stehen; die Marke aller Proben steht auch im Kopf X-Probe, darum zählen nur Proben ohne Pfadwert.
    public static IReadOnlyList<string> MarkenImProtokoll(IReadOnlyList<Ergebnis> ergebnisse, IReadOnlyList<string> zeilen)
    {
        var befunde = new List<string>();
        var ohnePfadwert = ergebnisse.Where(ergebnis => !ergebnis.Probe.Art.StartsWith("Pfadwert", StringComparison.Ordinal));
        foreach (var ergebnis in ohnePfadwert)
        {
            var zeile = zeilen.FirstOrDefault(text => text.Contains(ergebnis.Probe.Marke, StringComparison.OrdinalIgnoreCase));
            if (zeile is not null)
            {
                befunde.Add($"{ergebnis.Probe.Name}: H1 Die Marke steht im Protokoll: {zeile}");
            }
        }

        return befunde;
    }

    // Die Proben laufen nacheinander; jede Antwort ab 400 schreibt genau eine Zeile anfrage.abgewiesen. Die Zeilen werden in dieser Reihenfolge
    // zugeordnet; fehlt zu einer Antwort die Zeile, bleibt ihr Grund leer und I4 meldet es.
    public static IReadOnlyList<string> Befunde(IReadOnlyList<Ergebnis> ergebnisse, IReadOnlyList<Protokollzeile> abweisungen)
    {
        var befunde = new List<string>();
        var naechste = 0;
        foreach (var ergebnis in ergebnisse)
        {
            var grund = OrdneZeileZu(ergebnis.Probe, ergebnis.Erste, abweisungen, ref naechste);
            var istDieselbeAntwort = ReferenceEquals(ergebnis.Erste, ergebnis.Zweite);
            if (!istDieselbeAntwort)
            {
                OrdneZeileZu(ergebnis.Probe, ergebnis.Zweite, abweisungen, ref naechste);
            }

            var befundeDerProbe = Fehlerinvarianten.Pruefe(ergebnis.Probe, ergebnis.Erste, grund, ergebnis.Zweite);
            befunde.AddRange(befundeDerProbe.Select(befund => $"{ergebnis.Probe.Name}: {befund}"));
        }

        return befunde;
    }

    public async Task<Ergebnis> ProvoziereDieFremdeHerkunftAsync(string sitzung)
    {
        var weg = new Fehlerweg("POST", "/api/boards", "sitzung", false, true, [], []);
        var probe = new Fehlerprobe(weg, "fremde Herkunft", "POST", "/api/boards", "{\"titel\":\"Fremd\"}", "application/json", Ausweisart.Sitzung, "MARKE-0-1-xyz");
        var kopfzeilen = new List<string>(probe.Zusatzkopfzeilen()) { $"Cookie: {sitzung}", $"Origin: {FalscheMethode.FremdeHerkunft}" };
        var antwort = await _welt.Instanz.SendeRohMitMethodeAsync(probe.Methode, probe.Ziel, kopfzeilen, probe.Rumpf);
        return new Ergebnis(probe, antwort, antwort);
    }

    public static string Meldung(IReadOnlyList<string> befunde)
    {
        const int hoechstensGezeigt = 40;
        var gezeigt = befunde.Take(hoechstensGezeigt);
        return $"{befunde.Count} Befunde, die ersten {Math.Min(befunde.Count, hoechstensGezeigt)}:\n{string.Join('\n', gezeigt)}";
    }

    public static string Erfolge(IReadOnlyList<Ergebnis> ergebnisse)
    {
        var erfolge = ergebnisse.Where(ergebnis => ergebnis.Erste.Status < 400 && ergebnis.Probe.Methode != "GET");
        return string.Join("; ", erfolge.Select(ergebnis => $"{ergebnis.Probe.Name} → {ergebnis.Erste.Status}"));
    }

    public static string Unterschiede(IReadOnlyDictionary<string, long> vorher, IReadOnlyDictionary<string, long> nachher)
    {
        var geaendert = nachher.Where(paar => !vorher.TryGetValue(paar.Key, out var frueher) || frueher != paar.Value);
        return string.Join(", ", geaendert.Select(paar => $"{paar.Key}: {paar.Value}"));
    }

    public async Task<IReadOnlyDictionary<string, long>> LiesZeilenzahlenAsync()
    {
        await using var verbindung = new SqlConnection(_welt.Datenbankverbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT t.name, SUM(p.rows) FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1) GROUP BY t.name";
        var zahlen = new Dictionary<string, long>();
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            zahlen[leser.GetString(0)] = leser.GetInt64(1);
        }

        return zahlen;
    }

    private static string? OrdneZeileZu(Fehlerprobe probe, Rohantwort antwort, IReadOnlyList<Protokollzeile> abweisungen, ref int naechste)
    {
        var istAbweisung = antwort.Status >= 400;
        if (!istAbweisung)
        {
            return null;
        }

        var ende = Math.Min(abweisungen.Count, naechste + FensterBeimZuordnenDerZeilen);
        for (var index = naechste; index < ende; index++)
        {
            var zeile = abweisungen[index];
            var gehoert = zeile.Text("methode") == probe.Methode && zeile.Zahl("status") == antwort.Status;
            if (gehoert)
            {
                naechste = index + 1;
                return zeile.Text("grund");
            }
        }

        return null;
    }

    private Task<Rohantwort> SendeAsync(Testinstanz instanz, Fehlerprobe probe, string sitzung)
    {
        var kopfzeilen = new List<string>(probe.Zusatzkopfzeilen());
        if (probe.Ausweis == Ausweisart.Sitzung)
        {
            kopfzeilen.Add($"Cookie: {sitzung}");
        }

        if (probe.Ausweis == Ausweisart.Key)
        {
            kopfzeilen.Add($"Authorization: {_welt.Bearer}");
        }

        return instanz.SendeRohMitMethodeAsync(probe.Methode, probe.Ziel, kopfzeilen, probe.Rumpf);
    }
}
