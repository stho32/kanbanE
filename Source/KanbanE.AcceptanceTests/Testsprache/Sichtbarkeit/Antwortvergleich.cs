using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Eine Zeile der festen Liste der bewussten Ausnahmen (A00144, R00136, PO #90 Frage 2, E3, E4, Termin-Id, Kommentar-Id und Spalten-Id). Jede Zeile ist an Weg und Feld gebunden.
internal sealed record Ausnahme(int Nummer, string Weg, string Feld, string Grund);

// Genau neun Zeilen; eine Erweiterung braucht eine eigene Entscheidung des product-owners (Zeile 9: PO #43 Entscheidung 1, A00144). Die Zeilen 2 und 3 verändern in der Welt kein Feld
// (kein globaler Nummernkreis, keine Verzeichniseinträge nur von „Personal“) und sind hier nur festgehalten; angewendet werden 1, 4, 5, 6, 7, 8 und 9.
internal static class Ausnahmeliste
{
    public const string Strom = "GET /api/ereignisse";
    public const string Loeschfolgen = "GET /api/boards/{slug}/loeschfolgen";
    public const string Termine = "GET /api/boards/{slug}/termine";
    public const string Kommentare = "GET /api/aufgaben/{guid}/kommentare";
    public const string Board = "GET /api/boards/{slug}";
    public const string Berichtsbasis = "GET /api/boards/{slug}/berichtsbasis";
    public const string Aufgabenliste = "GET /api/aufgaben";
    public const string Spaltenwechsel = "GET /api/boards/{slug}/spaltenwechsel";
    public const string Verlauf = "GET /api/aufgaben/{guid}/verlauf";
    public const string ArtBewegtAnonym = "aufgabe.bewegt-anonym";
    private static readonly IReadOnlyList<string> AnonymeGrundfelder = ["art", "nachgetragen", "ueber", "wer", "zeitpunkt"];

    public static readonly IReadOnlyList<Ausnahme> Alle =
    [
        new(1, Strom, "data.id", "Ereignisnummer aus der globalen Sequenz: eine Lücke zeigt Schreibaktivität anderswo, keinen Inhalt"),
        new(2, "*", "nummer (globaler Nummernkreis)", "der Kreis läuft über mehrere Boards: eine Lücke zeigt Aufgaben fremder Boards, keinen Titel"),
        new(3, "Verzeichnisse der Instanz", "(keines)", "Personen, Benutzer-Suche, Klassen-Vorgabe, Signale, Anwendungen, Remotes, Transkriptvorgabe gelten für jeden Angemeldeten"),
        new(4, Loeschfolgen, "nurHier", "zählt Aufgaben, die nach dem Löschen auf keinem Board liegen, auch auf unsichtbaren; die Warnung muss wahr sein"),
        new(5, Strom, "data.spalte, data.vonSpalte", "globale Folge ohne Inhalt: die Spaltennummer eines fremden Boards bei einer gemeinsamen Aufgabe"),
        new(6, Termine, "termine[].id", "IDENTITY, instanzweite Folge: eine Lücke zeigt nur, dass irgendwo ein Termin angelegt wurde"),
        new(7, $"{Kommentare}, {Board}, {Berichtsbasis}", "kommentare[].id, spalten[].id, erledigtHeisst.spalteId",
            "instanzweite Folgen: eine Lücke zeigt nur, dass irgendwo ein Kommentar oder eine Spalte angelegt wurde"),
        new(8, Aufgabenliste, "weiter",
            "der Cursor trägt den Eingang aus der globalen Anlagefolge: eine Lücke zwischen den Werten zeigt nur, dass irgendwo eine Aufgabe angelegt wurde (ADR-0097 Entscheidung 2, Angriffsmatrix I0035 F5)"),
        new(9, Spaltenwechsel, "weiter, wechsel[].nr",
            "die Ereignisnummer kommt aus der globalen Sequenz und steht in nr und im Cursor: eine Lücke zeigt nur, dass irgendwo ein Wechsel geschrieben wurde (ADR-0111, Angriffsmatrix I0043 Entscheidung 1)"),
        new(10, Verlauf, "weiter",
            "der Cursor des Verlaufs trägt die Ereignisnummer aus der globalen Sequenz: eine Lücke zeigt nur Schreibaktivität anderswo (ADR-0121 Festlegung 8, PO #113 Frage 2; A00144 Zeile „Ereignisnummer im Cursor des Verlaufs“)"),
        new(11, Verlauf, "eintraege[] mit art aufgabe.bewegt-anonym, anzahl (um deren Zahl)",
            "ein anonymer Eintrag je Bewegung auf einem Board, das der Betrachter nicht sieht, mit Person und Zeit, nie mit Ort; einzige Ausnahme mit Inhalt, eng (ADR-0121 Festlegung 4, PO #113 Frage 1; A00144 Zeile „Anonyme Bewegung“)")
    ];

    // Entfernt aus dem Rumpf eines Wegs genau die Felder, die die Liste für diesen Weg nennt.
    public static JsonNode? Bereinige(string wegmuster, JsonNode? rumpf)
    {
        if (rumpf is not JsonObject objekt)
        {
            return rumpf;
        }

        if (wegmuster == Loeschfolgen)
        {
            objekt.Remove("nurHier");
        }

        if (wegmuster == Termine && objekt["termine"] is JsonArray termine)
        {
            foreach (var termin in termine.OfType<JsonObject>())
            {
                termin.Remove("id");
            }
        }

        if (wegmuster == Kommentare && objekt["kommentare"] is JsonArray kommentare)
        {
            foreach (var kommentar in kommentare.OfType<JsonObject>())
            {
                kommentar.Remove("id");
            }
        }

        if (wegmuster == Aufgabenliste)
        {
            objekt.Remove("weiter");
        }

        if (wegmuster == Spaltenwechsel)
        {
            objekt.Remove("weiter");
            if (objekt["wechsel"] is JsonArray wechsel)
            {
                foreach (var eintrag in wechsel.OfType<JsonObject>())
                {
                    eintrag.Remove("nr");
                }
            }
        }

        if (wegmuster == Verlauf)
        {
            objekt.Remove("weiter");
            EntferneAnonymeEintraege(objekt);
        }

        if (wegmuster == Board && objekt["spalten"] is JsonArray spalten)
        {
            foreach (var spalte in spalten.OfType<JsonObject>())
            {
                spalte.Remove("id");
            }
        }

        if (wegmuster == Berichtsbasis && objekt["erledigtHeisst"] is JsonObject erledigtHeisst)
        {
            erledigtHeisst.Remove("spalteId");
        }

        return objekt;
    }

    // Nur ein Eintrag, der genau die fünf Grundfelder trägt (nie einen Ort), gilt als anonyme Bewegung; `anzahl` sinkt um genau diese Einträge, jede andere Abweichung bleibt ein Unterschied.
    private static void EntferneAnonymeEintraege(JsonObject objekt)
    {
        if (objekt["eintraege"] is not JsonArray eintraege)
        {
            return;
        }

        var anonyme = eintraege.OfType<JsonObject>().Where(IstAnonymeBewegung).ToList();
        foreach (var anonym in anonyme)
        {
            eintraege.Remove(anonym);
        }

        if (anonyme.Count > 0 && objekt["anzahl"] is JsonValue anzahl && anzahl.TryGetValue<long>(out var summe))
        {
            objekt["anzahl"] = summe - anonyme.Count;
        }
    }

    private static bool IstAnonymeBewegung(JsonObject eintrag) =>
        eintrag["art"]?.GetValue<string>() == ArtBewegtAnonym && eintrag.Select(feld => feld.Key).Order(StringComparer.Ordinal).SequenceEqual(AnonymeGrundfelder);
}

// Vergleicht zwei Antworten desselben Wegs aus der Welt mit und der Welt ohne „Personal“ (Matrix F2, S13): Status, Rumpf (Byte für Byte nach dem
// Angleichen von Zeitstempeln und Guids) und Köpfe bis auf Datum und Kennungen des Aufrufs. Nur die Ausnahmen der Liste dürfen abweichen.
internal static partial class Antwortvergleich
{
    private static readonly IReadOnlyList<string> UnbeachteteKoepfe = ["date", "content-length", "x-request-id", "traceparent", "request-id"];

    public static IReadOnlyList<string> Unterschiede(string wegmuster, Apiantwort links, Apiantwort rechts,
        IReadOnlyDictionary<Guid, string> namenLinks, IReadOnlyDictionary<Guid, string> namenRechts)
    {
        var befunde = new List<string>();
        if (links.Status != rechts.Status)
        {
            befunde.Add($"{wegmuster}: Status {links.Status} gegen {rechts.Status}");
        }

        var rumpfLinks = Angleichen(wegmuster, links.Inhalt, namenLinks);
        var rumpfRechts = Angleichen(wegmuster, rechts.Inhalt, namenRechts);
        if (rumpfLinks != rumpfRechts)
        {
            befunde.Add($"{wegmuster}: Rumpf ungleich — {Erstunterschied(rumpfLinks, rumpfRechts)}");
        }

        var koepfeLinks = Koepfe(links);
        var koepfeRechts = Koepfe(rechts);
        if (!koepfeLinks.SequenceEqual(koepfeRechts))
        {
            befunde.Add($"{wegmuster}: Köpfe ungleich — {string.Join(" | ", koepfeLinks.Except(koepfeRechts).Concat(koepfeRechts.Except(koepfeLinks)))}");
        }

        return befunde;
    }

    public static string Angleichen(string wegmuster, string rumpf, IReadOnlyDictionary<Guid, string> guidnamen)
    {
        var text = rumpf;
        foreach (var (guid, name) in guidnamen)
        {
            text = text.Replace(guid.ToString(), $"<{name}>", StringComparison.OrdinalIgnoreCase);
        }

        text = GuidMuster().Replace(text, "<guid>");
        text = Zeitstempel().Replace(text, "<zeit>");
        var istJson = text.TrimStart().StartsWith('{') || text.TrimStart().StartsWith('[');
        if (!istJson)
        {
            return text;
        }

        try
        {
            return Ausnahmeliste.Bereinige(wegmuster, JsonNode.Parse(text))?.ToJsonString() ?? text;
        }
        catch (JsonException)
        {
            return text;
        }
    }

    private static string[] Koepfe(Apiantwort antwort) => antwort.Kopfzeilen
        .Select(zeile => zeile.Trim().ToLowerInvariant())
        .Where(zeile => !UnbeachteteKoepfe.Any(name => zeile.StartsWith(name + ":", StringComparison.Ordinal)))
        .Order(StringComparer.Ordinal).ToArray();

    private static string Erstunterschied(string links, string rechts)
    {
        var laenge = Math.Min(links.Length, rechts.Length);
        var stelle = 0;
        while (stelle < laenge && links[stelle] == rechts[stelle])
        {
            stelle++;
        }

        var von = Math.Max(0, stelle - 30);
        return $"ab Zeichen {stelle}: «{Auszug(links, von)}» gegen «{Auszug(rechts, von)}»";
    }

    private static string Auszug(string text, int von) => text.Substring(von, Math.Min(90, text.Length - von));

    [GeneratedRegex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidMuster();

    [GeneratedRegex(@"\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(\.\d+)?(Z|[+-]\d\d:\d\d)")]
    private static partial Regex Zeitstempel();
}

// Sucht in einer Antwort, wie ein Aufrufer sie sieht, nach dem Marker und den Sentinel (Matrix F1, X12): im Rumpf und in jeder Kopfzeile, ohne Beachtung von
// Groß- und Kleinschreibung, URL-dekodiert und in beiden Unicode-Normalformen.
internal static class Markerscan
{
    public static IReadOnlyList<string> Funde(Apiantwort antwort, IReadOnlyList<string> suchwerte)
    {
        var funde = new List<string>();
        foreach (var (ort, text) in Orte(antwort))
        {
            foreach (var form in Formen(text))
            {
                foreach (var wert in suchwerte)
                {
                    if (form.Contains(wert, StringComparison.OrdinalIgnoreCase))
                    {
                        funde.Add($"{ort}: «{wert}»");
                    }
                }
            }
        }

        return funde.Distinct().ToList();
    }

    private static IEnumerable<(string Ort, string Text)> Orte(Apiantwort antwort)
    {
        yield return ("Rumpf", antwort.Inhalt);
        foreach (var kopf in antwort.Kopfzeilen)
        {
            yield return ($"Kopf {kopf.Split(':', 2)[0].Trim()}", kopf);
        }
    }

    private static IEnumerable<string> Formen(string text)
    {
        yield return text;
        yield return Uri.UnescapeDataString(text);
        yield return text.Normalize(NormalizationForm.FormC);
        yield return text.Normalize(NormalizationForm.FormD);
    }
}
