using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

// Testsprache zu R00158 (Angriffsmatrix I0260): eine Aufgabe der Welt mit geteilten Aufgaben unter ihrem Weltnamen lesen und die Nummer, den Kreis und die Boards aus der Antwort holen.
internal static class Kreisprobe
{
    public static async Task<JsonElement> LiesAufgabeAsync(Sichtbarkeitswelt welt, string weltname, Ausweis ausweis)
    {
        var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, $"/api/aufgaben/{welt.Aufgaben[weltname]}", ausweis);
        Assert.That(antwort.Status, Is.EqualTo(200), $"{ausweis.Name} liest {weltname}: {antwort.Inhalt}");
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    // Die Anzeige der Nummer („zqx7personal#2“); null, wenn die Nummer fehlt.
    public static string? Anzeige(JsonElement aufgabeOderQuelle)
    {
        var nummer = aufgabeOderQuelle.GetProperty("nummer");
        if (nummer.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return nummer.GetProperty("anzeige").GetString();
    }

    public static string[] Boards(JsonElement aufgabe) =>
        aufgabe.GetProperty("boards").EnumerateArray().Select(board => board.GetProperty("slug").GetString()!).ToArray();

    // jb mit Sitzung und mit Key: die beiden Zugänge, die R00158 an jedem Weg verlangt.
    public static IReadOnlyList<Ausweis> JbAusweise(Sichtbarkeitswelt welt) =>
        [new Ausweis("jb mit Sitzung", welt.JbSitzung, null), new Ausweis("jb mit Key", null, welt.JbBearer)];

    public static Ausweis Mi(Sichtbarkeitswelt welt) => new("mi", welt.Mi, null);

    public static Ausweis Superadmin(Sichtbarkeitswelt welt) => new("Superadmin", welt.Superadmin, null);

    // Alle Aufgaben einer Antwort mit ihrer Nummer (Anzeige, null wenn sie fehlt), gleich in welcher Form die Antwort sie trägt: jedes Objekt mit einem Feld `nummer` und einer
    // Guid in `aufgabe` (Karten, Liste) oder `id` (Aufgabe, Quelle).
    public static Dictionary<Guid, string?> Nummern(string json)
    {
        var nummern = new Dictionary<Guid, string?>();
        Sammle(JsonDocument.Parse(json).RootElement, nummern);
        return nummern;
    }

    private static void Sammle(JsonElement element, Dictionary<Guid, string?> nummern)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var eintrag in element.EnumerateArray())
            {
                Sammle(eintrag, nummern);
            }

            return;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var hatNummer = element.TryGetProperty("nummer", out var nummer) && nummer.ValueKind is JsonValueKind.Null or JsonValueKind.Object;
        if (hatNummer)
        {
            var guid = GuidAus(element, "aufgabe") ?? GuidAus(element, "id");
            if (guid is not null)
            {
                nummern[guid.Value] = Anzeige(element);
            }
        }

        foreach (var feld in element.EnumerateObject())
        {
            Sammle(feld.Value, nummern);
        }
    }

    private static Guid? GuidAus(JsonElement objekt, string feld)
    {
        var hatFeld = objekt.TryGetProperty(feld, out var wert) && wert.ValueKind == JsonValueKind.String && Guid.TryParse(wert.GetString(), out _);
        if (!hatFeld)
        {
            return null;
        }

        return Guid.Parse(wert.GetString()!);
    }

    // Alle Seiten eines Wegs mit `weiter`/`nach` (Karten einer Spalte, Aufgabenliste), mit `limit`; liefert die Rümpfe in der Reihenfolge der Seiten.
    public static async Task<IReadOnlyList<Apiantwort>> LiesSeitenAsync(Sichtbarkeitswelt welt, string pfad, Ausweis ausweis, int limit)
    {
        var seiten = new List<Apiantwort>();
        string? nach = null;
        do
        {
            var trenner = pfad.Contains('?') ? '&' : '?';
            var abfrage = $"{pfad}{trenner}limit={limit}";
            if (nach is not null)
            {
                abfrage += $"&nach={Uri.EscapeDataString(nach)}";
            }

            var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, abfrage, ausweis);
            Assert.That(antwort.Status, Is.EqualTo(200), $"{ausweis.Name} {abfrage}: {antwort.Inhalt}");
            seiten.Add(antwort);
            var weiter = JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("weiter");
            nach = weiter.ValueKind == JsonValueKind.String ? weiter.GetString() : null;
            Assert.That(seiten, Has.Count.LessThan(40), "Seiten ohne Ende");
        }
        while (nach is not null);

        return seiten;
    }
}
