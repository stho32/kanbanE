using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed record Koerperfeld(string Name, string Typ);

// Ein Weg der Prüfmenge (A00121): eine Zeile api.endpunkt ohne den Fangweg, ergänzt um Körperfelder und Abfragen aus der API-Beschreibung.
internal sealed record Fehlerweg(string Methode, string Muster, string Zugangsgrenze, bool IstAnonym, bool HatKoerper,
    IReadOnlyList<Koerperfeld> Koerperfelder, IReadOnlyList<string> Abfragen)
{
    private const string Fangweg = "*";

    public static IReadOnlyList<Fehlerweg> Lies(IReadOnlyList<Protokollzeile> wegzeilen, JsonElement beschreibung)
    {
        var wege = new List<Fehlerweg>();
        foreach (var zeile in wegzeilen.Where(zeile => zeile.Text("methode") != Fangweg))
        {
            wege.Add(LiesWeg(zeile, beschreibung));
        }

        return wege;
    }

    // Positivkontrolle der Prüfmenge: jede Zeile außer dem Fangweg ist ein Weg; fehlt einer, ist der Beweis über alle Wege keiner.
    public static string? FehlendeWege(IReadOnlyList<Protokollzeile> wegzeilen, IReadOnlyList<Fehlerweg> wege)
    {
        var erwartet = wegzeilen.Where(zeile => zeile.Text("methode") != Fangweg).Select(zeile => $"{zeile.Text("methode")} {Routenbedingung(zeile.Text("pfad")!)}").ToList();
        var vorhanden = wege.Select(weg => $"{weg.Methode} {weg.Muster}").ToList();
        var fehlend = erwartet.Except(vorhanden).ToList();
        var stimmtDieZahl = wege.Count == wegzeilen.Count - wegzeilen.Count(zeile => zeile.Text("methode") == Fangweg);
        if (fehlend.Count == 0 && stimmtDieZahl)
        {
            return null;
        }

        return $"{wege.Count} Wege für {wegzeilen.Count} Zeilen api.endpunkt, es fehlen: {string.Join(", ", fehlend)}";
    }

    public IReadOnlyList<string> Parameternamen()
    {
        var namen = new List<string>();
        var rest = Muster;
        while (true)
        {
            var anfang = rest.IndexOf('{', StringComparison.Ordinal);
            if (anfang < 0)
            {
                return namen;
            }

            var ende = rest.IndexOf('}', anfang);
            var angabe = rest[(anfang + 1)..ende];
            var doppelpunkt = angabe.IndexOf(':', StringComparison.Ordinal);
            if (doppelpunkt >= 0)
            {
                angabe = angabe[..doppelpunkt];
            }

            namen.Add(angabe);
            rest = rest[(ende + 1)..];
        }
    }

    private static Fehlerweg LiesWeg(Protokollzeile zeile, JsonElement beschreibung)
    {
        var methode = zeile.Text("methode")!;
        var muster = Routenbedingung(zeile.Text("pfad")!);
        var istAnonym = zeile.Text("anonym") == "immer";
        var zugangsgrenze = zeile.Text("zugangsgrenze")!;
        var felder = new List<Koerperfeld>();
        var abfragen = new List<string>();
        var hatKoerper = false;
        var hatOperation = TryFindeOperation(beschreibung, methode, muster, out var operation);
        if (hatOperation)
        {
            hatKoerper = operation.TryGetProperty("requestBody", out var koerper);
            if (hatKoerper)
            {
                felder.AddRange(LiesKoerperfelder(beschreibung, koerper));
            }

            abfragen.AddRange(LiesAbfragen(operation));
        }

        return new Fehlerweg(methode, muster, zugangsgrenze, istAnonym, hatKoerper, felder, abfragen);
    }

    private static string Routenbedingung(string pfad) => System.Text.RegularExpressions.Regex.Replace(pfad, @":[^{}]+(?=\})", "");

    private static bool TryFindeOperation(JsonElement beschreibung, string methode, string muster, out JsonElement operation)
    {
        operation = default;
        var hatPfad = beschreibung.GetProperty("paths").TryGetProperty(muster, out var pfad);
        if (!hatPfad)
        {
            return false;
        }

        return pfad.TryGetProperty(methode.ToLowerInvariant(), out operation);
    }

    private static IEnumerable<Koerperfeld> LiesKoerperfelder(JsonElement beschreibung, JsonElement koerper)
    {
        var inhalt = koerper.GetProperty("content").GetProperty("application/json");
        var schema = Schemaziel(beschreibung, inhalt.GetProperty("schema"));
        var hatEigenschaften = schema.TryGetProperty("properties", out var eigenschaften);
        if (!hatEigenschaften)
        {
            yield break;
        }

        foreach (var eigenschaft in eigenschaften.EnumerateObject())
        {
            var typ = "string";
            var hatTyp = Schemaziel(beschreibung, eigenschaft.Value).TryGetProperty("type", out var angabe);
            if (hatTyp)
            {
                typ = angabe.ToString();
            }

            yield return new Koerperfeld(eigenschaft.Name, typ);
        }
    }

    private static IEnumerable<string> LiesAbfragen(JsonElement operation)
    {
        var hatParameter = operation.TryGetProperty("parameters", out var parameter);
        if (!hatParameter)
        {
            return [];
        }

        return parameter.EnumerateArray()
            .Where(eintrag => eintrag.GetProperty("in").GetString() == "query")
            .Select(eintrag => eintrag.GetProperty("name").GetString()!)
            .ToList();
    }

    private static JsonElement Schemaziel(JsonElement beschreibung, JsonElement schema)
    {
        var istVerweis = schema.TryGetProperty("$ref", out var verweis);
        if (!istVerweis)
        {
            return schema;
        }

        var name = verweis.GetString()!.Split('/').Last();
        return beschreibung.GetProperty("components").GetProperty("schemas").GetProperty(name);
    }
}
