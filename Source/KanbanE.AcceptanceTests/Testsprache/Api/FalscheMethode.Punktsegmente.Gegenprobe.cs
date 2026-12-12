using System.Collections.Immutable;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Gegenprobe (Ziel 3, kein Überblocken): jedes Rohziel ohne Punktsegment behält Status und Körper des Ausgangsstands. Die Festwerte stammen aus dem
// laufenden Programm am Stand vor der Sperre (Testdaten/punktsegment-alt.json), nicht aus dem Gedächtnis und nicht zur Laufzeit gelockert.
internal sealed partial class FalscheMethode
{
    public const string FestwerteVorDerSperre = "punktsegment-alt.json";
    public const string AusgabeDerFestwerte = "KANBANE_PUNKT_ALT";

    private static readonly ImmutableArray<string> KeinePunktsegmente =
    [
        "...", "....", "%2e%2e%2e", "..;", "..;/x", "%2e%2e;x", "%252e%252e", "%252e", "%2e%2e%2f", "%2e%2e%2F", "a%2f%2e%2e%2fb", "..%2f..",
        "\\..\\x", "..\\", "%5c..%5c", "//", "e//spalten", "///", "%2%65%2e", "%2e%2e%20", "%2e%2e%09", "%2e%2e%0a", "%20..",
        ".a", "a..", "a.b", "a.", "..a", "%2ea", "%EF%BC%8E%EF%BC%8E", "%C0%AE%C0%AE", "%u002e%u002e", "%2e%2e%00", "..#f", "..%3f",
        "%2e%2e%3F", "..%3Fx"
    ];

    private static readonly ImmutableArray<(string Methode, string Vorlage)> Gegenprobewege =
    [
        ("DELETE", "/api/boards/entwicklung/spalten/{0}"), ("GET", "/api/wer/{0}/vorlieben"), ("GET", "/{0}")
    ];

    public async Task DannBehaeltJedesZielOhnePunktsegmentSeineAntwortVorDerSperreAsync()
    {
        var mi = await MiAsync();
        var utf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
        var gemessen = new SortedDictionary<string, (int Status, string Koerper)>(StringComparer.Ordinal);
        foreach (var (methode, vorlage) in Gegenprobewege)
        {
            foreach (var form in KeinePunktsegmente)
            {
                var ziel = string.Format(System.Globalization.CultureInfo.InvariantCulture, vorlage, form);
                var antwort = await RufeRohAsync(methode, ziel, mi);
                gemessen[$"{methode} {ziel}"] = (antwort.Status, utf8.GetString(antwort.Koerper));
            }
        }

        var ausgabe = Environment.GetEnvironmentVariable(AusgabeDerFestwerte);
        var haltFestwerteFest = !string.IsNullOrEmpty(ausgabe);
        if (haltFestwerteFest)
        {
            var zeilen = gemessen.Select(paar => Festwert.Aus(paar.Key, paar.Value.Status, paar.Value.Koerper));
            File.WriteAllText(ausgabe!, JsonSerializer.Serialize(zeilen, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            Assert.Inconclusive($"Aufzeichnung: {gemessen.Count} Festwerte nach {ausgabe} geschrieben, nichts geprüft (Variable {AusgabeDerFestwerte} entfernen für den Prüflauf)");
        }

        var festwerte = JsonSerializer.Deserialize<List<Festwert>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Testdaten", FestwerteVorDerSperre)))!;
        Assert.That(festwerte, Has.Count.EqualTo(Gegenprobewege.Length * KeinePunktsegmente.Length), "Positivkontrolle: jede Zeile hat ihren Festwert");
        var befunde = new List<string>();
        foreach (var fest in festwerte)
        {
            var hatZiel = gemessen.TryGetValue(fest.Ziel, out var ist);
            var istGleich = hatZiel && Festwert.Aus(fest.Ziel, ist.Status, ist.Koerper) == fest;
            if (!istGleich)
            {
                befunde.Add($"{fest.Ziel}: vorher {fest.Status} (Körper {fest.Laenge} Zeichen), jetzt {ist.Status} {ist.Koerper[..Math.Min(ist.Koerper.Length, 80)]}");
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(gemessen.Values.Select(wert => wert.Koerper), Has.None.Contain("pfad.ungueltig"));
        Assert.That(gemessen.Values.Select(wert => wert.Status).Distinct().Count(), Is.GreaterThan(1), "Positivkontrolle: die Zeilen antworten verschieden");
    }

    // Nur die von Startseite.Lade eingesetzten Versionen hängen vom Inhalt anderer Dateien ab.
    [GeneratedRegex("""(?<=\s(?:src|href)="/[A-Za-z0-9_.-]+\.(?:js|css))\?v=[0-9a-f]{12}(?=")""")]
    private static partial Regex RessourcenFingerabdruck();

    internal sealed record Festwert(string Ziel, int Status, int Laenge, string Pruefsumme, string Anfang)
    {
        public static Festwert Aus(string ziel, int status, string koerper)
        {
            var vergleichstext = RessourcenFingerabdruck().Replace(koerper, string.Empty);
            var pruefsumme = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(vergleichstext)));
            var anfang = vergleichstext[..Math.Min(vergleichstext.Length, 40)];
            return new Festwert(ziel, status, vergleichstext.Length, pruefsumme, anfang);
        }
    }
}
