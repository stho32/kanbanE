using System.Text;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00112 K13 (ADR-0073 Entscheidung 6): was Kestrel vor der Anwendung abweist, wird belegt und nicht zugesichert.
internal sealed partial class Fehlerform
{
    private const string KestrelMarke = "MARKE-K";

    public sealed record Kestrelantwort(string Probe, string Marke, int? Status, int Koerperlaenge, string Koerper, int Antwortlaenge);

    public async Task<IReadOnlyList<Kestrelantwort>> SendeDieKestrelProbenAsync()
    {
        var host = new Uri(_welt.Instanz.Adresse).Authority;
        var ergebnisse = new List<Kestrelantwort>();
        foreach (var (name, marke, anfrage) in KestrelProben(host))
        {
            var antwort = await _welt.Instanz.SendeBytesUnveraendertAsync(Encoding.ASCII.GetBytes(anfrage));
            ergebnisse.Add(LiesAntwort(name, marke, antwort));
        }

        return ergebnisse;
    }

    public async Task<int> RufeDieInstanzAuskunftAsync()
    {
        var antwort = await _welt.Instanz.RufeAsync("/api/instanz");
        return antwort.Status;
    }

    public async Task<IReadOnlyList<Protokollzeile>> ProtokollNachDemEndeAsync()
    {
        await _welt.Instanz.BeendeGeordnetAsync();
        return _welt.Instanz.Konsolenprotokoll();
    }

    private static IEnumerable<(string Name, string Marke, string Anfrage)> KestrelProben(string host)
    {
        const string ende = "\r\n\r\n";
        var kopfsumme = string.Concat(Enumerable.Range(0, 40).Select(nummer => $"X-Probe-{nummer}: {new string('a', 1000)}\r\n"));
        yield return ("ungültige Anforderungszeile", $"{KestrelMarke}1-xyz", $"GXT /api/{KestrelMarke}1-xyz{ende}");
        yield return ("zu lange Anforderungszeile", $"{KestrelMarke}2-xyz", $"GET /api/{KestrelMarke}2-xyz{new string('a', 20000)} HTTP/1.1\r\nHost: {host}{ende}");
        yield return ("Kopfsumme über der Grenze", $"{KestrelMarke}3-xyz", $"GET /api/{KestrelMarke}3-xyz HTTP/1.1\r\nHost: {host}\r\n{kopfsumme}Connection: close{ende}");
        yield return ("nicht unterstützte Protokollversion", $"{KestrelMarke}4-xyz", $"GET /api/{KestrelMarke}4-xyz HTTP/9.9\r\nHost: {host}{ende}");
        yield return ("ungültiger Host", $"{KestrelMarke}5-xyz", $"GET /api/{KestrelMarke}5-xyz HTTP/1.1\r\nHost: a b{ende}");
    }

    private static Kestrelantwort LiesAntwort(string probe, string marke, byte[] antwort)
    {
        var text = Encoding.Latin1.GetString(antwort);
        var hatAntwort = text.StartsWith("HTTP/", StringComparison.Ordinal);
        if (!hatAntwort)
        {
            return new Kestrelantwort(probe, marke, null, 0, "", antwort.Length);
        }

        var statuszeile = text[..text.IndexOf("\r\n", StringComparison.Ordinal)];
        var status = int.Parse(statuszeile.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);
        var kopfende = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        var koerper = "";
        if (kopfende >= 0)
        {
            koerper = text[(kopfende + 4)..];
        }

        return new Kestrelantwort(probe, marke, status, koerper.Length, koerper, antwort.Length);
    }
}
