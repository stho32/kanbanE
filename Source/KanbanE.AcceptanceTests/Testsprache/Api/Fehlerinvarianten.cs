using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Die Invarianten I1 bis I6 aus A00121 je Antwort mit Status ab 400; rein, die Antwort und die Zeile anfrage.abgewiesen kommen als Parameter.
internal static partial class Fehlerinvarianten
{
    public static readonly IReadOnlyList<int> ErlaubteStatus = [400, 401, 403, 404, 405, 408, 409, 413, 415, 429, 503];

    private const string JsonTyp = "content-type: application/json; charset=utf-8";
    private const string KeinCache = "cache-control: no-store";
    private static readonly ImmutableArray<string> Ausnahmespuren = ["Exception", "StackTrace", "System.", "Microsoft.", "   at ", ".cs:", "SELECT ", "Stapel"];

    public static IReadOnlyList<string> Pruefe(Fehlerprobe probe, Rohantwort antwort, string? gemerkterGrund, Rohantwort? wiederholung)
    {
        var befunde = new List<string>();
        var istFehler = antwort.Status >= 400;
        if (!istFehler)
        {
            return befunde;
        }

        PruefeStatus(antwort, befunde);
        PruefeInhaltstyp(antwort, befunde);
        PruefeNichtCachefaehig(antwort, befunde);
        PruefeKoerper(probe, antwort, gemerkterGrund, befunde);
        PruefeEingabeUndAusnahme(probe, antwort, befunde);
        PruefeWiederholung(antwort, wiederholung, befunde);
        return befunde;
    }

    private static void PruefeStatus(Rohantwort antwort, List<string> befunde)
    {
        var istErlaubt = ErlaubteStatus.Contains(antwort.Status);
        if (!istErlaubt)
        {
            befunde.Add($"I1 Status {antwort.Status} steht nicht in der Liste {string.Join(' ', ErlaubteStatus)}");
        }
    }

    private static void PruefeInhaltstyp(Rohantwort antwort, List<string> befunde)
    {
        var istJson = antwort.Kopfzeilen.Contains(JsonTyp);
        if (!istJson)
        {
            var angabe = antwort.Kopfzeilen.FirstOrDefault(kopf => kopf.StartsWith("content-type:", StringComparison.Ordinal));
            if (angabe is null)
            {
                angabe = "Content-Type fehlt";
            }

            befunde.Add($"I2 Content-Type ist nicht application/json; charset=utf-8 ({angabe})");
        }
    }

    private static void PruefeNichtCachefaehig(Rohantwort antwort, List<string> befunde)
    {
        var istNichtCachefaehig = antwort.Kopfzeilen.Contains(KeinCache);
        if (!istNichtCachefaehig)
        {
            befunde.Add("I2 Cache-Control: no-store fehlt an der Fehlerantwort");
        }
    }

    private static void PruefeKoerper(Fehlerprobe probe, Rohantwort antwort, string? gemerkterGrund, List<string> befunde)
    {
        var istHead = probe.Methode == "HEAD";
        if (istHead)
        {
            return;
        }

        var istLeer = antwort.Koerper.Length == 0;
        if (istLeer)
        {
            befunde.Add("I3 Körper ist leer");
            return;
        }

        var hatObjekt = TryLiesObjekt(antwort.Koerper, out var felder, out var anzahlFehler);
        if (!hatObjekt)
        {
            befunde.Add("I3 Körper ist kein JSON-Objekt (Klartext, HTML oder Array)");
            return;
        }

        PruefeFelder(felder, anzahlFehler, gemerkterGrund, befunde);
    }

    private static void PruefeFelder(Dictionary<string, JsonElement> felder, int anzahlFehler, string? gemerkterGrund, List<string> befunde)
    {
        var hatGenauEinFehlerfeld = anzahlFehler == 1 && felder.TryGetValue("fehler", out var fehler) && fehler.ValueKind == JsonValueKind.String;
        if (!hatGenauEinFehlerfeld)
        {
            befunde.Add($"I3 Körper hat nicht genau ein Textfeld fehler (gezählt: {anzahlFehler})");
            return;
        }

        var code = felder["fehler"].GetString()!;
        var passtZumMuster = CodeMuster().IsMatch(code);
        if (!passtZumMuster)
        {
            befunde.Add($"I3 fehler passt nicht zum Muster ^[a-z0-9]+([.-][a-z0-9]+)*$: {code}");
        }

        foreach (var name in felder.Keys.Where(name => name != "fehler"))
        {
            var verstoss = Zusatzfelder.Verstoss(code, name);
            if (verstoss is not null)
            {
                befunde.Add($"I3 {verstoss}");
            }
        }

        var gleichtDemGemerktenGrund = gemerkterGrund == code;
        if (!gleichtDemGemerktenGrund)
        {
            befunde.Add($"I4 fehler {code} gleicht nicht dem Grund der Zeile anfrage.abgewiesen (Grund: {gemerkterGrund})");
        }
    }

    private static void PruefeEingabeUndAusnahme(Fehlerprobe probe, Rohantwort antwort, List<string> befunde)
    {
        var koerper = Encoding.UTF8.GetString(antwort.Koerper);
        var kopf = string.Join('\n', antwort.Kopfzeilen);
        var hatMarkeImKoerper = koerper.Contains(probe.Marke, StringComparison.OrdinalIgnoreCase);
        var hatMarkeImKopf = kopf.Contains(probe.Marke, StringComparison.OrdinalIgnoreCase);
        if (hatMarkeImKoerper || hatMarkeImKopf)
        {
            befunde.Add("I5 Die Marke der Eingabe steht in der Antwort");
        }

        var spur = Ausnahmespuren.FirstOrDefault(text => koerper.Contains(text, StringComparison.Ordinal));
        if (spur is not null)
        {
            befunde.Add($"I5 Der Körper trägt eine Spur von Ausnahme oder SQL: {spur}");
        }
    }

    // Die Bremse (429) hängt am Zustand: eine zweite Anfrage darf dort anders antworten.
    private static void PruefeWiederholung(Rohantwort antwort, Rohantwort? wiederholung, List<string> befunde)
    {
        var istVergleichbar = wiederholung is not null && antwort.Status != 429;
        if (!istVergleichbar)
        {
            return;
        }

        var istGleich = wiederholung!.Status == antwort.Status
            && wiederholung.Koerper.AsSpan().SequenceEqual(antwort.Koerper)
            && wiederholung.VergleichbareKopfzeilen.SequenceEqual(antwort.VergleichbareKopfzeilen);
        if (!istGleich)
        {
            befunde.Add($"I6 Die Wiederholung antwortet anders ({antwort.Status} gegen {wiederholung.Status})");
        }
    }

    private static bool TryLiesObjekt(byte[] koerper, out Dictionary<string, JsonElement> felder, out int anzahlFehler)
    {
        felder = [];
        anzahlFehler = 0;
        try
        {
            using var dokument = JsonDocument.Parse(koerper);
            var istObjekt = dokument.RootElement.ValueKind == JsonValueKind.Object;
            if (!istObjekt)
            {
                return false;
            }

            foreach (var eigenschaft in dokument.RootElement.EnumerateObject())
            {
                felder[eigenschaft.Name] = eigenschaft.Value.Clone();
                if (eigenschaft.Name == "fehler")
                {
                    anzahlFehler++;
                }
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    [GeneratedRegex("^[a-z0-9]+([.-][a-z0-9]+)*$")]
    private static partial Regex CodeMuster();
}
